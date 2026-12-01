using System;
using System.Collections.Generic;

using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using ExceedERP.Core.Domain;
using ExceedERP.Core.Domain.Common;
using ExceedERP.Core.Domain.Common.HRM;
using ExceedERP.Core.Domain.Global;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Core.Domain.HRM;
using ExceedERP.Core.Domain.HRM.SelfCare;
using ExceedERP.DataAccess.Context;
using ExceedERP.Web.Areas.Common.Controllers;
using ExceedERP.Web.Areas.HRM.Controllers.Profile;
using Microsoft.Ajax.Utilities;
using ExceedERP.Web.Controllers;
using ExceedERP.Web.Helpers;
using ExceedERP.Helpers.Common;
using Lookup = ExceedERP.Core.Domain.Common.HRM.Lookup;
using ExceedERP.Core.Domain.Finance.GL;
using ExceedERP.Web.Hubs;

namespace ExceedERP.Web.Areas.HRM.Controllers.SelfCare
{
    [AuthorizeRoles(HrmConstants.HRDepartmentHead)]
    public class RecruitmentRequestController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        public ActionResult Index()
        {

            PopulateViewData();
            return View();
        }
        private void PopulateViewData()
        {
            //List<string> mybraches = UserInformationHelper.GetUserBranchs(User.Identity.Name);
            var structres = db.Lookups.Where(x => x.LookupType == LookUpTypes.JOB_TITLE).AsQueryable();
            ViewData["jobTitles"] = structres;
            ViewData["branches"] = db.Branch;//.Where(x => mybraches.Contains(x.BranchId.ToString()));

            GetStatusType();
            HRMInputs inputs = new HRMInputs();
            var list = inputs.GetEmployees(User.Identity.Name);
            ViewData["EmployeeList"] = list.Where(x => x.IsActive);

            //List<MainCompanyStructure> allDepartment = new List<MainCompanyStructure>();
            var departments = db.MainCompanyStructures.ToList();
            //allDepartment.AddRange(departments);
            ViewData["Departments"] = departments;
            var periodList = db.GLFiscalYears;
            ViewData["PeriodList"] = periodList != null ? periodList.ToList() : new List<GlFiscalYear>();

            var employeName = db.Person_Employee.ToList();
            ViewData["EmployeeName"] = employeName;

            ViewData["Department"] = db.MainCompanyStructures.ToList();

        }
        private void GetStatusType()
        {
            var ststus = Enum.GetValues(typeof(RequestStatus))
                .Cast<RequestStatus>().ToList();

            var ststuses = ststus.Select(s => new { Text = s.ToString(), Value = s.ToString() });
            ViewData["RequestStatus"] = ststuses;
        }

        //previous
        public void GetDepartments1()
        {
            List<MainCompanyStructure> allDepartment = new List<MainCompanyStructure>();
            var departments = db.MainCompanyStructures.Where(x => x.Parent == 0).FirstOrDefault();
            if (departments != null)
            {
                var deptlevelOne = db.MainCompanyStructures.Where(x => x.Parent == departments.OrgStructureId).ToList();
                if (deptlevelOne.Any())
                {
                    foreach (var a in deptlevelOne)
                    {
                        var departmentLevelTwo =
                            db.MainCompanyStructures.Where(x => x.Parent == a.OrgStructureId).ToList();
                        if (departmentLevelTwo.Any())
                        {
                            foreach (var b in departmentLevelTwo)
                            {
                                allDepartment.Add(b);
                            }
                        }
                        allDepartment.Add(a);
                    }
                }
            }
            ViewData["Departments"] = allDepartment;
        }
        public ActionResult RecruitmentRequest_Read([DataSourceRequest]DataSourceRequest request)
        {
            var workUnits = GetRequestWorkUnits();
            var branchIds = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);

            var recruitmentrequest = db.RecruitmentRequest
                .Where(x => branchIds.Contains(x.BranchId) && workUnits.Contains(x.OrgStructureId))
                .OrderBy(x => x.Date);

            DataSourceResult result = recruitmentrequest.ToDataSourceResult(request, recruitmentRequest => new
            {
                RecruitmentRequestId = recruitmentRequest.RecruitmentRequestId,
                OrgStructureId = recruitmentRequest.OrgStructureId,
                GlFiscalYearId = recruitmentRequest.GlFiscalYearId,
                EmploymentType = recruitmentRequest.EmploymentType,
                LookupId = recruitmentRequest.LookupId,
                NoOfCurrentStaff = recruitmentRequest.NoOfCurrentStaff,
                NoOfShouldBeStaff = recruitmentRequest.NoOfShouldBeStaff,
                NoOfVaccantPostion = recruitmentRequest.NoOfVaccantPostion,
                PlanType = recruitmentRequest.PlanType,
                Date = recruitmentRequest.Date,
                CreatedBy = recruitmentRequest.CreatedBy,
                DateCreated = recruitmentRequest.DateCreated,
                ModifiedBy = recruitmentRequest.ModifiedBy,
                LastModified = recruitmentRequest.LastModified,
                OrgBranchName = recruitmentRequest.OrgBranchName,
                BranchId = recruitmentRequest.BranchId,
                //DepartmentSendForApprovalBy = recruitmentRequest.DepartmentSendForApprovalBy,
                //DepartmentSendForApprovalTime = recruitmentRequest.DepartmentSendForApprovalTime,
                //IsDepartmentSendForApproval = recruitmentRequest.IsDepartmentSendForApproval,
                //DepartmentOnlineApprovedBy = recruitmentRequest.DepartmentOnlineApprovedBy,
                //DepartmentOnlineApprovedTime = recruitmentRequest.DepartmentOnlineApprovedTime,
                //IsDepartmentOnlineApproved = recruitmentRequest.IsDepartmentOnlineApproved,
                OnlineApprovedBy = recruitmentRequest.OnlineApprovedBy,
                OnlineApprovedTime = recruitmentRequest.OnlineApprovedTime,
                IsOnlineApproved = recruitmentRequest.IsOnlineApproved,
            });

            return Json(result);
        }

        private IQueryable<int> GetRequestWorkUnits()
        {
            var employeeId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            var placement = db.Placements.FirstOrDefault(x => x.EmployeeId == employeeId && x.isCurrent && x.IsHead);
            if (placement == null)
                return db.MainCompanyStructures.Where(x => false).Select(x => x.OrgStructureId);

            var workUnitId = placement.OrgStructureId;
            return db.MainCompanyStructures
                .Where(x => x.OrgStructureId == workUnitId || (x.IsActive && x.Parent == workUnitId))
                .Select(x => x.OrgStructureId);
        }

        public JsonResult GetRequestBranches()
        {
            var branchIds = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);
            var branches = db.Branch.Where(x => x.IsActive && branchIds.Contains(x.BranchId))
                .Select(x => new { x.BranchId, x.Name }).ToList();
            return Json(branches, JsonRequestBehavior.AllowGet);
        }

        private int CountCurrentStaff(int branchId, int workUnitId, int jobTitleId)
        {
            return db.Placements.Count(x => x.BranchId == branchId && x.OrgStructureId == workUnitId &&
                                           x.LookupId == jobTitleId && x.isCurrent);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult RecruitmentRequest_Create([DataSourceRequest]DataSourceRequest request, RecruitmentRequest recruitmentRequest)
        {
            ModelState.Clear();
            var branchIds = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);
            if (!branchIds.Contains(recruitmentRequest.BranchId) ||
                !GetRequestWorkUnits().Contains(recruitmentRequest.OrgStructureId))
            {
                ModelState.AddModelError("", "Select a location and work unit available to your account.");
                return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
            }

            var plan = db.JobTitleMapping.FirstOrDefault(x => x.BranchId == recruitmentRequest.BranchId &&
                x.OrgStructureId == recruitmentRequest.OrgStructureId && x.LookupId == recruitmentRequest.LookupId);
            if (plan == null)
            {
                ModelState.AddModelError("", "No staffing plan was found for the selected location, work unit, and job title.");
                return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
            }

            var currentStaff = CountCurrentStaff(recruitmentRequest.BranchId, recruitmentRequest.OrgStructureId, recruitmentRequest.LookupId);
            var availablePositions = Math.Max(0, plan.Quntity - currentStaff);
            if (recruitmentRequest.NoOfVaccantPostion == 0)
                recruitmentRequest.NoOfVaccantPostion = availablePositions;

            if (recruitmentRequest.NoOfVaccantPostion <= 0)
                ModelState.AddModelError("", "Enter a requested vacancy count greater than zero.");
            else if (recruitmentRequest.NoOfVaccantPostion > availablePositions)
                ModelState.AddModelError("", "Requested vacancies cannot exceed the available positions.");

            if (!db.GLFiscalYears.Any(x => x.GlFiscalYearId == recruitmentRequest.GlFiscalYearId))
                ModelState.AddModelError("", "Select a valid period.");

            var employeeId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            var placement = db.Placements.FirstOrDefault(x => x.isCurrent && x.EmployeeId == employeeId);
            if (placement != null && recruitmentRequest.LookupId == placement.LookupId)
                ModelState.AddModelError("", "You cannot request recruitment for your own job title.");

            if (!ModelState.IsValid)
                return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));

            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                if (db.RecruitmentRequest.Any(x => x.LookupId == recruitmentRequest.LookupId &&
                    x.OrgStructureId == recruitmentRequest.OrgStructureId &&
                    x.GlFiscalYearId == recruitmentRequest.GlFiscalYearId && x.BranchId == recruitmentRequest.BranchId))
                {
                    ModelState.AddModelError("", "This job has already been requested for the selected period.");
                    return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
                }
                var entity = new RecruitmentRequest
                {
                    OrgStructureId = recruitmentRequest.OrgStructureId,
                    EmploymentType = recruitmentRequest.EmploymentType,
                    GlFiscalYearId = recruitmentRequest.GlFiscalYearId,
                    LookupId = recruitmentRequest.LookupId,
                    NoOfCurrentStaff = currentStaff,
                    NoOfShouldBeStaff = plan.Quntity,
                    PlanType = plan.PlanType,
                    NoOfVaccantPostion = recruitmentRequest.NoOfVaccantPostion,
                    Date = DateTime.Now,
                    CreatedBy = User.Identity.Name,
                    DateCreated = DateTime.Now,
                    ModifiedBy = recruitmentRequest.ModifiedBy,
                    LastModified = recruitmentRequest.LastModified,
                    OrgBranchName = recruitmentRequest.BranchId.ToString(),
                    BranchId = recruitmentRequest.BranchId,
                };

                db.RecruitmentRequest.Add(entity);
                db.SaveChanges();
                transaction.Commit();
                recruitmentRequest.RecruitmentRequestId = entity.RecruitmentRequestId;
                recruitmentRequest.NoOfCurrentStaff = entity.NoOfCurrentStaff;
                recruitmentRequest.NoOfShouldBeStaff = entity.NoOfShouldBeStaff;
                recruitmentRequest.PlanType = entity.PlanType;
                recruitmentRequest.OrgBranchName = entity.OrgBranchName;
                recruitmentRequest.Date = entity.Date;
                recruitmentRequest.DateCreated = entity.DateCreated;
                recruitmentRequest.CreatedBy = entity.CreatedBy;
            }

            #region operation log

            UserHelper.OperationLog(Request.UserHostAddress, "RecruitmentRequest ", "Success", User.Identity.Name, User.Identity.Name + " add new Recruitment Request at date " + DateTime.Today.ToShortDateString(), Modules.HRM);

            #endregion

            #region notification

            var empid = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            var superviorId = EmployeeHelper.GetSupervisor(empid);

            var deptOfHead = db.Placements.FirstOrDefault(x => x.EmployeeId == superviorId && x.isCurrent);
            if (deptOfHead != null)
            {
                var dept = db.MainCompanyStructures.FirstOrDefault(x =>
                    x.OrgStructureId == deptOfHead.OrgStructureId);
                if (dept != null)
                {
                    var deptName = dept.Name;
                    NotifModels notif = new NotifModels
                    {
                        UserId = UserInformationHelper.GetEmployeeUserId(superviorId),
                        Title = "Recruitment Request",
                        Message = $" {UserInformationHelper.GetEmployeeFullName(User.Identity.Name)}  has requested Recruitment for { deptName }"
                    };

                    Notify.NotifyUser(notif);
                }
            }

            #endregion
            return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult RecruitmentRequest_Update([DataSourceRequest]DataSourceRequest request, RecruitmentRequest recruitmentRequest)
        {
            ModelState.Clear();
            var plan = db.JobTitleMapping.FirstOrDefault(x => x.BranchId == recruitmentRequest.BranchId &&
                x.OrgStructureId == recruitmentRequest.OrgStructureId && x.LookupId == recruitmentRequest.LookupId);
            if (plan != null)
            {
                recruitmentRequest.NoOfCurrentStaff = CountCurrentStaff(recruitmentRequest.BranchId, recruitmentRequest.OrgStructureId, recruitmentRequest.LookupId);
                recruitmentRequest.NoOfShouldBeStaff = plan.Quntity;
                recruitmentRequest.PlanType = plan.PlanType;
                if (recruitmentRequest.NoOfVaccantPostion == 0)
                    recruitmentRequest.NoOfVaccantPostion = Math.Max(0, plan.Quntity - recruitmentRequest.NoOfCurrentStaff);
            }
            if (ModelState.IsValid)
            {
                var entity = new RecruitmentRequest
                {
                    RecruitmentRequestId = recruitmentRequest.RecruitmentRequestId,
                    OrgStructureId = recruitmentRequest.OrgStructureId,
                    GlFiscalYearId = recruitmentRequest.GlFiscalYearId,
                    EmploymentType = recruitmentRequest.EmploymentType,
                    LookupId = recruitmentRequest.LookupId,
                    NoOfVaccantPostion = recruitmentRequest.NoOfVaccantPostion,
                    NoOfCurrentStaff = recruitmentRequest.NoOfCurrentStaff,
                    NoOfShouldBeStaff = recruitmentRequest.NoOfShouldBeStaff,
                    PlanType = recruitmentRequest.PlanType,
                    Date = DateTime.Now,
                    CreatedBy = recruitmentRequest.CreatedBy,
                    DateCreated = recruitmentRequest.DateCreated,
                    ModifiedBy = User.Identity.Name,
                    LastModified = DateTime.Now,
                    OrgBranchName = recruitmentRequest.OrgBranchName,
                    BranchId = recruitmentRequest.BranchId,
                };

                db.RecruitmentRequest.Attach(entity);
                db.Entry(entity).State = EntityState.Modified;
                db.SaveChanges();

                #region operation log

                UserHelper.OperationLog(Request.UserHostAddress, "RecruitmentRequest ", "Success", User.Identity.Name, User.Identity.Name + " update Recruitment Request at date " + DateTime.Today.ToShortDateString(), Modules.HRM);

                #endregion
            }

            return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
        }
        public string CheckPostions(int OrgId, int title)
        {
            var toBepostions = db.JobTitleMapping.Where(x => x.OrgStructureId == OrgId && x.LookupId == title).FirstOrDefault();
            var currentStaff = db.Placements.Count(x => x.OrgStructureId == OrgId && x.LookupId == title);
            var quantity = toBepostions?.Quntity ?? 0;

            return quantity + "-" + currentStaff + "-" + (quantity - currentStaff);
        }
        public ActionResult SendForApproval()
        {
            var status =
                     db.RequestesStatus.Where(x => x.RequestId == HRMInputs.RequestId && x.ReferenceType == HRMInputs.ReferenceType).ToList();
            string messages = "";
            if (status.Any())
            {
                foreach (var s in status)
                {
                    if (s.Status == RequestStatus.APPROVE)
                    {
                        messages = "The Request is already approved!!";
                        return new JavaScriptResult() { Script = "alert('" + messages + "');" };
                    }
                    if (s.Status == RequestStatus.WAITING_FOR_APPROVAL)
                    {
                        messages = "The Request is already send for approval!!";
                        return new JavaScriptResult() { Script = "alert('" + messages + "');" };
                    }

                }
            }
            RequestesStatus requestesStatus;
            db = new ExceedDbContext();
            requestesStatus =
                db.RequestesStatus.Where(
                    x =>
                        x.RequestId == HRMInputs.RequestId &&
                        x.ReferenceType == HRMInputs.ReferenceType && x.Status == RequestStatus.WAITING_FOR_APPROVAL).FirstOrDefault();
            db = new ExceedDbContext();
            if (requestesStatus == null)
            {
                var entityy = new RequestesStatus
                {
                    RequestId = HRMInputs.RequestId,
                    ReferenceType = HRMInputs.ReferenceType,
                    Status = RequestStatus.WAITING_FOR_APPROVAL,
                    Date = DateTime.Now,
                    DateReqStatAm = XAPI.EthiopicDateTime.GetEthiopicDate(DateTime.Now.Day, DateTime.Now.Month, DateTime.Now.Year)
                };

                db.RequestesStatus.Add(entityy);
                db.SaveChanges();
            }
            else
            {
                var entity = new RequestesStatus
                {
                    RequestStatusId = requestesStatus.RequestStatusId,
                    RequestId = requestesStatus.RequestId,
                    ReferenceType = requestesStatus.ReferenceType,
                    Status = requestesStatus.Status,
                    Date = requestesStatus.Date,
                    Remark = requestesStatus.Remark,
                    DateReqStatAm = XAPI.EthiopicDateTime.GetEthiopicDate(requestesStatus.Date.Day, requestesStatus.Date.Month, requestesStatus.Date.Year),
                };

                db.RequestesStatus.Attach(entity);
                db.RequestesStatus.Remove(entity);
                db.SaveChanges();
                db = new ExceedDbContext();

                var entityy = new RequestesStatus
                {
                    RequestId = HRMInputs.RequestId,
                    ReferenceType = HRMInputs.ReferenceType,
                    Status = RequestStatus.WAITING_FOR_APPROVAL,
                    Date = DateTime.Now,
                    DateReqStatAm = XAPI.EthiopicDateTime.GetEthiopicDate(DateTime.Now.Day, DateTime.Now.Month, DateTime.Now.Year)
                };

                db.RequestesStatus.Add(entityy);
                db.SaveChanges();
            }

            return RedirectToAction("Index");
        }
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult RecruitmentRequest_Destroy([DataSourceRequest]DataSourceRequest request, RecruitmentRequest recruitmentRequest)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {
                var entity = new RecruitmentRequest
                {
                    RecruitmentRequestId = recruitmentRequest.RecruitmentRequestId,
                    OrgStructureId = recruitmentRequest.OrgStructureId,
                    GlFiscalYearId = recruitmentRequest.GlFiscalYearId,
                    EmploymentType = recruitmentRequest.EmploymentType,
                    LookupId = recruitmentRequest.LookupId,
                    NoOfVaccantPostion = recruitmentRequest.NoOfVaccantPostion,
                    NoOfCurrentStaff = recruitmentRequest.NoOfCurrentStaff,
                    NoOfShouldBeStaff = recruitmentRequest.NoOfShouldBeStaff,
                    PlanType = recruitmentRequest.PlanType,
                    CreatedBy = recruitmentRequest.CreatedBy,
                    DateCreated = recruitmentRequest.DateCreated,
                    ModifiedBy = recruitmentRequest.ModifiedBy,
                    LastModified = recruitmentRequest.LastModified,
                    OrgBranchName = recruitmentRequest.OrgBranchName,
                    BranchId = recruitmentRequest.BranchId,
                };
                #region delete log
                UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name, "Deleted recruitment request of work unit" + recruitmentRequest.OrgBranchName + " and job title" + recruitmentRequest.LookupId);
                #endregion
                db.RecruitmentRequest.Attach(entity);
                db.RecruitmentRequest.Remove(entity);
                db.SaveChanges();
            }

            return Json(new[] { recruitmentRequest }.ToDataSourceResult(request, ModelState));
        }
        public JsonResult GetJobTitle(int OrgStructureId)
        {
            db = new ExceedDbContext();
            var orgs = db.JobTitleMapping.Where(x => x.OrgStructureId == OrgStructureId).ToList();
            List<Lookup> titleList = new List<Lookup>();
            if (orgs.Any())
            {
                titleList = new List<Lookup>();
                foreach (var title in orgs)
                {
                    var lookup = db.Lookups.Where(x => x.LookupId == title.LookupId).FirstOrDefault();
                    if (!titleList.Contains(lookup))
                    {
                        titleList.Add(lookup);
                    }

                }
            }
            return Json(titleList.Select(p => new { LookupId = p.LookupId, Description = p.Description }), JsonRequestBehavior.AllowGet);


        }
        public string GetNoofShouldBe(int workunit, int jobtitle, int branch)
        {
            var jobTitle = db.JobTitleMapping.FirstOrDefault(x => x.LookupId == jobtitle && x.OrgStructureId == workunit && x.BranchId == branch);
            if (jobTitle == null)
                return "0-0-0";

            var currentStaff = CountCurrentStaff(branch, workunit, jobtitle);
            return jobTitle.Quntity + "-" + currentStaff + "-" + Math.Max(0, jobTitle.Quntity - currentStaff);
        }
        [HttpPost]
        public decimal GetNoOfCurrentStaff(int workunit, int jobtitle)
        {
            return db.Placements.Count(x => x.OrgStructureId == workunit && x.LookupId == jobtitle);
        }
        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
