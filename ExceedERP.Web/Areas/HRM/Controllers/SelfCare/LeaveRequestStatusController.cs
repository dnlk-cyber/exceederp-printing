using System;
using System.Collections.Generic;
﻿using System.Data.Entity;
﻿using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using ExceedERP.Core.Domain;
using ExceedERP.Core.Domain.Common;
﻿using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
﻿using ExceedERP.DataAccess.Context;
using ExceedERP.Web.Controllers;
using ExceedERP.Core.Domain.Finance.GL;
using ExceedERP.Core.Domain.HRM.SelfCare;
 using ExceedERP.Web.Helpers;
using ExceedERP.Helpers.Common;
using System.IO;
using ExceedERP.Core.Domain.Common.HRM;

namespace ExceedERP.Web.Areas.HRM.Controllers.SelfCare
{
    [AuthorizeRoles(HrmConstants.HRAdmin, HrmConstants.HRDepartmentHead)]
    public class LeaveRequestStatusController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        private readonly CacheData CacheData = new CacheData();

        public ActionResult Index()
        {
            PopulateViewData();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRoles(HrmConstants.HRAdmin)]
        public ActionResult VoidLeave(int id)
        {
            var branches = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var leave = db.LeaveRequest.SingleOrDefault(x => x.LeaveRequestId == id && branches.Contains(x.BranchId));
                if (leave == null || leave.IsVoid ||
                    (!leave.IsOnlineApproved && !leave.IsDepartmentOnlineApproved && !(leave.IsSendForApproval &&
                        db.Placements.Any(p => p.EmployeeId == leave.EmployeeId && p.isCurrent && p.CheckCEO))))
                    return Json(new { success = false, message = "This leave request cannot be voided." });

                if (leave.Type == LeaveType.SICK_LEAVE && db.Terminations.Any(x =>
                    x.EmployeeId == leave.EmployeeId && x.ApplicationDate == leave.From
                    && x.IsOnlineApproved && x.Reason.StartsWith("Leave days exceed ")))
                {
                    return Json(new { success = false, message = "This sick leave triggered a termination. Resolve the termination before voiding the leave." });
                }

                var requester = leave.RequesterId.HasValue
                    ? UserInformationHelper.GetEmployeeUserId(leave.RequesterId.Value)
                    : leave.CreatedBy;
                if (string.IsNullOrWhiteSpace(requester))
                    requester = leave.CreatedBy;
                if (string.IsNullOrWhiteSpace(requester))
                    requester = UserInformationHelper.GetEmployeeUserId(leave.EmployeeId);
                if (string.IsNullOrWhiteSpace(requester))
                    return Json(new { success = false, message = "The requester account could not be found." });

                var requesterId = UserInformationHelper.GetEmployeeId(requester);
                if (requesterId <= 0)
                    return Json(new { success = false, message = "The requester has no linked employee profile." });

                var now = DateTime.Now;
                const string returnMessage = "HR voided your leave request. Edit the returned draft in Self-care and send it for approval again.";

                var taken = db.Leaves.Where(x => x.RequestId == id
                    && x.EmployeeId == leave.EmployeeId && x.LeaveType == leave.Type).ToList();
                if (leave.Type == LeaveType.ANNUAL)
                {
                    var allocations = db.LeaveUsageTrackingForVoids
                        .Where(x => x.LeaveRequestId == id && x.EmployeeId == leave.EmployeeId && x.IsActive)
                        .ToList();
                    if (allocations.Count == 0 && (leave.IsOnlineApproved || taken.Count > 0 ||
                        db.RequestesStatus.Any(x => x.RequestId == id && x.ReferenceType == "Leave" && x.Status == RequestStatus.APPROVE)))
                        return Json(new { success = false, message = "Use the existing Annual Leave Return workflow for this request. Its balance allocation could not be found." });

                    foreach (var allocation in allocations.GroupBy(x => x.GlFisicalYearId))
                    {
                        var entitlement = db.LeavesEntitle.SingleOrDefault(x =>
                            x.EmployeeId == leave.EmployeeId && x.GlFiscalYearId == allocation.Key);
                        if (entitlement == null)
                            return Json(new { success = false, message = "An annual leave entitlement is missing. The request was left unchanged." });

                        entitlement.Balance += allocation.Sum(x => x.Amount);
                        entitlement.IsExpired = false;
                        foreach (var usage in allocation) usage.IsActive = false;
                    }
                }

                var draft = new LeaveRequest
                {
                    EmployeeId = leave.EmployeeId,
                    EmployeeCode = leave.EmployeeCode,
                    RequesterId = requesterId,
                    IsForOther = requesterId != leave.EmployeeId,
                    BranchId = leave.BranchId,
                    BusinessUnitId = leave.BusinessUnitId,
                    LookupId = leave.LookupId,
                    GlFiscalYearId = leave.GlFiscalYearId,
                    Type = leave.Type,
                    Day = leave.Day,
                    MorningOrAfternoon = leave.MorningOrAfternoon,
                    Hours = leave.Hours,
                    From = leave.From,
                    To = leave.To,
                    FromAmharic = leave.FromAmharic,
                    ToAmharic = leave.ToAmharic,
                    FromTime = leave.FromTime,
                    ToTime = leave.ToTime,
                    LeaveDays = leave.LeaveDays,
                    LeaveBalance = leave.LeaveBalance,
                    ExactDeserveLeaveDays = leave.ExactDeserveLeaveDays,
                    LeaveActionTypes = leave.LeaveActionTypes,
                    Reason = leave.Reason,
                    Remark = leave.Remark,
                    RequestDate = now,
                    DateCreated = now,
                    CreatedBy = requester
                };
                db.LeaveRequest.Add(draft);

                db.Leaves.RemoveRange(taken);
                leave.IsVoid = true;
                leave.VoidBy = User.Identity.Name;
                leave.VoidTime = now;
                leave.Status = "Voided";
                leave.IsDepartmentSendForApproval = false;
                leave.IsSendForApproval = false;
                leave.IsDepartmentOnlineApproved = false;
                leave.IsProjectManagerApproved = null;
                leave.IsHRManagerApproved = null;
                leave.IsOnlineApproved = false;

                db.RequestesStatus.Add(new RequestesStatus
                {
                    RequestId = id,
                    ReferenceType = "Leave",
                    Status = RequestStatus.REJECT,
                    Date = now,
                    DateReqStatAm = XAPI.EthiopicDateTime.GetEthiopicDate(now.Day, now.Month, now.Year),
                    ChangedBy = User.Identity.Name,
                    ApproverId = UserInformationHelper.GetEmployeeId(User.Identity.Name),
                    Remark = returnMessage
                });
                db.SaveChanges();
                db.Notifications.Add(new ExceedERP.Core.Domain.Common.Notification
                {
                    SentTo = requester,
                    Title = "Leave request returned",
                    Details = $"Leave request #{id}. {returnMessage} Draft #{draft.LeaveRequestId}.",
                    DetailsUrl = Url.Action("Index", "LeaveRequestPersonal", new { area = "HRM" }),
                    Date = now
                });
                db.SaveChanges();
                transaction.Commit();

                return Json(new { success = true });
            }
        }

        private void PopulateViewData()
        {

            ViewData["PeriodList"] = CacheData.GetFiscalYearCaches().Select(
                             i => new
                             {
                                 Name = i.Name,
                                 GlFiscalYearId = i.Id,
                             }).AsQueryable();



            ViewData["EmployeeList"] = CacheData.GetEmployeeCaches().Select(
                  i => new
                  {
                      FullNameAmharic = i.AmharicName,
                      FullNameaEnglish = i.Name,
                      FullName = i.Name,
                      FullNameCode = i.Code + " " + i.Name,
                      EmployeeCode = i.Code,
                      EmployeeId = i.Id,

                  }).AsQueryable();

            ViewData["branches"] = CacheData.GetBranchCaches().Select(
              i => new
              {
                  Name = i.Name,
                  BranchId = i.Id,
              }).AsQueryable(); ;

            ViewData["businessUnits"] = CacheData.GetBusinessUnitCaches().Select(
               i => new
               {
                   Name = i.Name,
                   BusinessUnitId = i.Id,
               }).AsQueryable();
            ViewData["Department"] = CacheData.GetWorkUnitCaches().Select(
               i => new
               {
                   Name = i.Name,
                   OrgStructureId = i.Id,
               }).AsQueryable();
            ViewData["isEthiopicDate"] = db.DatePreferenceSettings.FirstOrDefault()?.UseEthiopianDate;
            ViewData["jobTitle"] = CacheData.GetJobTitlesCaches().Select(
              i => new
              {
                  Description = i.Name,
                  LookupId = i.Id,
              }).AsQueryable();

        }
        public JsonResult UpdateLeaveRequestinfo()
        {
            try
            {
                // Load current placements
                var currentPlacements = db.Placements
                    .Where(x => x.isCurrent)
                    .ToList();

                if (!currentPlacements.Any())
                {
                    return Json(new
                    {
                        success = true,
                        message = "No current placements found."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Load employees who have current placements
                var employeeIds = currentPlacements
                    .Select(p => p.EmployeeId)
                    .Distinct()
                    .ToList();

                // Find all leave requests missing LookupId
                var leaveRequests = db.LeaveRequest
                    .Where(e => employeeIds.Contains(e.EmployeeId) &&
                                (!e.LookupId.HasValue || e.LookupId == 0))
                    .ToList();

                // Dictionary for quick lookup
                var currentPlacementDic = currentPlacements
                    .ToDictionary(p => p.EmployeeId, p => p);

                // Update each leave request
                foreach (var leaveRequest in leaveRequests)
                {
                    if (currentPlacementDic.TryGetValue(leaveRequest.EmployeeId, out var placement))
                    {
                        leaveRequest.LookupId = placement.LookupId;
                        leaveRequest.BusinessUnitId = placement.BusinessUnitId;
                        leaveRequest.BranchId = placement.BranchId;
                        db.Entry(leaveRequest).State = EntityState.Modified;
                    }
                }

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = $"Successfully updated {leaveRequests.Count} leave requests."
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Unexpected error occurred.",
                    details = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        public string CheckStatus(int masterId)
        {
            if (db.LeaveRequest.Any(x => x.LeaveRequestId == masterId && x.IsVoid))
                return "voided";

            var reques = db.RequestesStatus.Where(x => x.RequestId == masterId && x.ReferenceType == "Leave").FirstOrDefault();
            if (reques != null)
            {
                var checkApprove = db.RequestesStatus.Where(x => x.RequestId == masterId && x.ReferenceType == "Leave" && x.Status == RequestStatus.APPROVE).FirstOrDefault();
                if (checkApprove != null)
                {
                    return "approved";
                }
                var deptApproval = db.RequestesStatus.Where(x => x.RequestId == masterId && x.ReferenceType == "Leave" && x.Status == RequestStatus.DEPARTMENT_APPROVAL).FirstOrDefault();
                if (deptApproval != null)
                {
                    return "Dapproved";
                }
                return "false";
            }
            return "false";
        }

        public ActionResult LeaveRequest_Read([DataSourceRequest] DataSourceRequest request)
        {
            List<int> myBranches = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);

            // company workflow setting
            var workflowSetting = db.CompanyLeaveWorkflowSettings.FirstOrDefault();

            bool useProjectManagerApproval = workflowSetting != null && workflowSetting.UseProjectManagerApproval;

            // base query
            var ceoIds = db.Placements.Where(p => p.isCurrent && p.CheckCEO).Select(p => p.EmployeeId);
            var leaveRequests = db.LeaveRequest.Where(lr =>
                myBranches.Contains(lr.BranchId) &&
                (lr.IsDepartmentOnlineApproved || (ceoIds.Contains(lr.EmployeeId) && lr.IsSendForApproval) ||
                 (lr.Type != LeaveType.ANNUAL && lr.IsOnlineApproved) ||
                 (lr.IsVoid && lr.Status == "Voided")));

            // if company uses PM approval,
            // only show PM approved requests for final HR approval
            if (useProjectManagerApproval)
            {
                leaveRequests = leaveRequests.Where(lr =>
                    lr.IsProjectManagerApproved == true || ceoIds.Contains(lr.EmployeeId) ||
                    (lr.Type != LeaveType.ANNUAL && lr.IsOnlineApproved) ||
                    (lr.IsVoid && lr.Status == "Voided"));
            }
            var hrManagerSetting = db.CompanyApprovalSettings.FirstOrDefault(x => x.IsEnabled &&x.Module==Core.Domain.HRM.Company.ApprovalModule.Leave&& x.Role == Core.Domain.HRM.Company.ApprovalRole.HRManager);

            bool hrManagerEabled = hrManagerSetting != null;
            if (hrManagerEabled)
            {
                leaveRequests = leaveRequests.Where(lr =>
                    lr.IsHRManagerApproved == true || ceoIds.Contains(lr.EmployeeId) ||
                    (lr.Type != LeaveType.ANNUAL && lr.IsOnlineApproved) ||
                    (lr.IsVoid && lr.Status == "Voided"));
            }

            // targeted correlated subquery instead of grouping the whole RequestesStatus table (was very slow on first load)
            var query =
                from lr in leaveRequests
                let latestStatus = db.RequestesStatus
                    .Where(r => r.ReferenceType == "Leave" && r.RequestId == lr.LeaveRequestId)
                    .OrderByDescending(r => r.RequestStatusId)
                    .Select(r => (RequestStatus?)r.Status)
                    .FirstOrDefault()
                orderby lr.RequestDate descending
                select new
                {
                    LeaveRequestId = lr.LeaveRequestId,
                    EmployeeId = lr.EmployeeId,
                    BranchId = lr.BranchId,
                    BusinessUnitId = lr.BusinessUnitId,
                    LookupId = lr.LookupId,
                    From = lr.From,
                    GlFiscalYearId = lr.GlFiscalYearId,
                    To = lr.To,
                    LeaveDays = lr.LeaveDays,
                    LeaveBalance = lr.LeaveBalance,
                    Type = lr.Type,
                    Reason = lr.Reason,
                    Remark = lr.Remark,
                    RequestDate = lr.RequestDate,
                    FromAmharic = lr.FromAmharic,
                    ToAmharic = lr.ToAmharic,

                    IsApproved = latestStatus == RequestStatus.APPROVE,
                    IsChangeInDepartment = latestStatus == RequestStatus.DEPARTMENT_APPROVAL,
                    IsPending = latestStatus == RequestStatus.PEND,
                    IsRejected = latestStatus == RequestStatus.REJECT,
                    IsWaiting = latestStatus == RequestStatus.WAITING_FOR_APPROVAL,

                    EmployeeCode = lr.Employee.EmployeeCode, // use navigation property instead of separate query
                   Day = lr.Day,
                    Status = lr.Status,
                    DepartmentSendForApprovalBy = lr.DepartmentSendForApprovalBy,
                    DepartmentSendForApprovalTime = lr.DepartmentSendForApprovalTime,
                    IsDepartmentSendForApproval = lr.IsDepartmentSendForApproval,
                    IsSendForApproval = lr.IsSendForApproval,
                    DepartmentOnlineApprovedBy = lr.DepartmentOnlineApprovedBy,
                    DepartmentOnlineApprovedTime = lr.DepartmentOnlineApprovedTime,
                    IsDepartmentOnlineApproved = lr.IsDepartmentOnlineApproved,
                    IsProjectManagerApproved = lr.IsProjectManagerApproved,
                    ProjectManagerApprovedBy = lr.ProjectManagerApprovedBy,
                    ProjectManagerApprovedDate = lr.ProjectManagerApprovedDate,
                    OnlineApprovedBy = lr.OnlineApprovedBy,
                    OnlineApprovedTime = lr.OnlineApprovedTime,
                    IsOnlineApproved = lr.IsOnlineApproved,
                    IsVoid = lr.IsVoid,
                    VoidBy = lr.VoidBy,
                    VoidTime = lr.VoidTime
                };

            DataSourceResult result = query.ToDataSourceResult(request);

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        public ActionResult UploadDocument(int leaveRequestId, HttpPostedFileBase file, string txtValue)
        {
            try
            {
                if (file.ContentLength > 0)
                {

                    var fileName = Path.GetFileName(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Content/Images/" + leaveRequestId.ToString() + "-" + AttachmentType.DOCUMENT), leaveRequestId.ToString() + "-" + txtValue + "-" + fileName);

                    var mainPath = Path.Combine(Server.MapPath("~/Content/Images/" + leaveRequestId.ToString() + "-" + AttachmentType.DOCUMENT));

                    if (!Directory.Exists(mainPath))
                    {
                        Directory.CreateDirectory(mainPath);
                    }
                    if (!System.IO.File.Exists(path))
                    {
                        file.SaveAs(path);

                        var entity = new Attachment
                        {

                            Reference = leaveRequestId.ToString(),
                            Description = leaveRequestId.ToString() + "-" + txtValue + "-" + fileName,
                            FileName = txtValue,
                            FileType = file.ContentType,
                            ReferenceType = AttachmentType.DOCUMENT,
                            Index = 0,
                            URL = path,
                            Remark = leaveRequestId.ToString()
                        };
                        db.Attachments.Add(entity);

                        db.SaveChanges();
                        ViewBag.Message = "Upload successful";
                    }

                }
                else
                {

                    ViewBag.Message = "The file is existed";

                }
                return RedirectToAction("Index");
            }
            catch
            {
                ViewBag.Message = "Upload failed";
                return RedirectToAction("Upload");
            }
        }

        public ActionResult DownloadDoument(string filename, string attachId)
        {
            int.TryParse(attachId, out int attachmentId);
            var record = db.Attachments.Find(attachmentId);

            return File(record.URL, "application/force-download", Path.GetFileName(record.URL));
        }

        public ActionResult RefreshBussinessUnitAndBranch()
        {
            var leaveRequests = db.LeaveRequest.ToList();
            foreach (var employeeLeave in leaveRequests)
            {
                var placement = db.Placements.Where(x => x.EmployeeId == employeeLeave.EmployeeId && x.isCurrent).FirstOrDefault();
                if(placement != null)
                {
                    employeeLeave.BranchId = placement.BranchId;
                    employeeLeave.BusinessUnitId = placement.BusinessUnitId;
                    db.LeaveRequest.Attach(employeeLeave);
                    db.Entry(employeeLeave).State = EntityState.Modified;
                    db.SaveChanges();
                }
            }
            return RedirectToAction("Index");

        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
