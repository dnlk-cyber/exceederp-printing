using ExceedERP.ApplicationServices.FleetManagement.FleetMaintenance;
using ExceedERP.ApplicationServices.FleetManagement.FleetRegistration;
using ExceedERP.Core.Domain.Common;
using ExceedERP.Core.Domain.FleetManagement;
using ExceedERP.Core.Domain.Maintenance;
using ExceedERP.DataAccess.Context;
using ExceedERP.Helpers.Common;
using ExceedERP.Web.Areas.FleetManagement.Models;
using ExceedERP.Web.Helpers;
using ExceedERP.Web.Hubs;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace ExceedERP.Web.Areas.Maintenance.Controllers
{
    [AuthorizeRoles(MaintenanceRoles.MaintenanceRequestor, MaintenanceRoles.MaintenanceRequestApprover, MaintenanceRoles.MaintenanceServiceApprover)]
    public class JobRequestController : Controller
    {
        private readonly CacheData CacheData = new CacheData();
        private readonly IFleetService _FleetService;
        private IAdministrativeApprovalService _AdministrativeApprovalService;
        private readonly ITechnicalJobApprovalService _TechnicalJobApprovalService;
        private readonly IEquipmentIdentityService _EquipmentIdentityService;
        public const string Finished = "Finished";
        public const string Pending = "Pending";
        public const string Active = "Active";
        private ExceedDbContext db = new ExceedDbContext();
        public JobRequestController()
        {

            _TechnicalJobApprovalService = new TechnicalJobApprovalService();
            _AdministrativeApprovalService = new AdministrativeJobApprovalService();
            _EquipmentIdentityService = new EquipmentIdentityService();
            _FleetService = new FleetService();
        }

        // GET: /FleetManagement/JobRequest/
        public ActionResult Index()
        {
            PopulateViewData();
            //ViewData["EquipmentsList"] = db.EquipmentInformation.Select(e => new { e.EquipmentInformationId, e.LicensePlate, e.DeviceNumber }).ToList();
            ViewData["Customer"] = db.OrganizationCustomers.ToList();
            var companySetting = db.RequestToInspections.FirstOrDefault();
            ViewBag.setting = companySetting != null && companySetting.Remark == "MOTI";
            ViewData["MaintenanceCenter"] = CacheData.GetMaintenanceCenterCaches().Select(
        i => new
        {
            Name = i.Name,
            Id = i.Id
        }).AsQueryable();
            return View();
        }
        private void PopulateViewData()
        {
            var employee = db.Person_Employee;
            var selectedEmployee = employee.Select(
                i => new
                {
                    Name = i.FirstNameEnglish + " " + i.MiddleNameEnglish + " " + i.LastNameEnglish,
                    Code = i.EmployeeId
                }).AsQueryable();
            ViewData["personEmployees"] = selectedEmployee;
            var branches = CacheData.GetBranchCaches().Select(
         i => new
         {
             Name = i.Name,
             Id = i.Id
         }).AsQueryable();
            var structure = db.MainCompanyStructures;

        
            ViewData["Structure"] = structure;

            ViewData["Branches"] = branches;

            if (GlobalHelper.IsMultipleBusinessUnit())
            {
                var businessUnits = CacheData.GetBusinessUnitCaches().Select(
         i => new
         {
             Name = i.Name,
             Id = i.Id
         }).AsQueryable();
                ViewData["BusinessUnits"] = businessUnits;
            }

            var items = db.ApSetupItems.ToList();
            ViewData["Items"] = items;
           ViewData["Department"]=
               db.MainCompanyStructures
                    .Select(x => new { Value=x.OrgStructureId, Text=x.Name });
           
        }
        public ActionResult JobRequest_Read([DataSourceRequest] DataSourceRequest request, string JobID)
        {

            //var JobRequest = db.JobRequest.ToList();
            IQueryable<JobRequest> JobRequest = db.JobRequest.AsQueryable();
            var result = JobRequest.ToDataSourceResult(request, x => new
            {
                IsSentBackToReception = x.IsSentBackToReception,
                Num = x.Num,
                HasInsurance = x.HasInsurance,
                Source = x.Source,
                VeheicleReceptionFormId = x.VeheicleReceptionFormId,
                IsHighPriority = x.IsHighPriority,
                IsOnlineApproved = x.IsOnlineApproved,
                IsSecondOnlineApproved = x.IsSecondOnlineApproved,
                IsSecondSendForApproval = x.IsSecondSendForApproval,
                IsSendForApproval = x.IsSendForApproval,
                IsVoid = x.IsVoid,
                JobOrderStatus = x.JobOrderStatus,
                JobRequestId = x.JobRequestId,
                LastKmHr = x.LastKmHr,
                FromBranchId = x.FromBranchId,
                LastModified = x.LastModified,
                LicensePlate = x.LicensePlate,
                MaintenanceCenter = x.MaintenanceCenter,
                MaintenanceCenterId = x.MaintenanceCenterId,
                DivisionId = x.DivisionId,
                Model = x.Model,
                CreateJobOrder = x.CreateJobOrder,
                ModifiedBy = x.ModifiedBy,
                Odometer = x.Odometer,
                OnlineApprovedBy = x.OnlineApprovedBy,
                OnlineApprovedTime = x.OnlineApprovedTime,
                OnlineTransferredTime = x.OnlineTransferredTime,
                OperatorName = x.OperatorName,
                OrgBranchName = x.OrgBranchName,
                OrgStructureId = x.OrgStructureId,
                Remark = x.Remark,
                Requester = x.Requester,
                RequesterId = x.RequesterId,
                RequestNumber = x.RequestNumber,
                SecondOnlineApprovedBy = x.SecondOnlineApprovedBy,
                SecondOnlineApprovedTime = x.SecondOnlineApprovedTime,
                SecondSendForApprovalBy = x.SecondSendForApprovalBy,
                SecondSendForApprovalTime = x.SecondSendForApprovalTime,
                SendForApprovalBy = x.SendForApprovalBy,
                SendForApprovalTime = x.SendForApprovalTime,
                Status = x.Status,
                IsPM = x.IsPM,
                EquipmentName = x.EquipmentName,
                EquipmentType = x.EquipmentType,
                EstmatedCostAmount = x.EstmatedCostAmount,
                FuelAmount = x.FuelAmount,
                CustomerId = x.CustomerId,
                DeliveredDate = x.DeliveredDate,
                DateCreated = x.DateCreated,
                BusinessUnitId = x.BusinessUnitId,
                BranchId = x.BranchId,



            });

            return Json(result);
        }

        public ActionResult Admin_Approve([DataSourceRequest] DataSourceRequest request, AdministrativeJobApprovalVM model, string Id)
        {
            string Odometer = string.Empty;
            string EquipmentType = string.Empty;
            string AssetNum = string.Empty;
            string PlateNum = string.Empty;
            Guid EquipmentTypeId = Guid.Empty;
            ModelState.Remove("AdministrativeJobId");
            ModelState.Remove("AdministrativeJobDepartmentApprovalID");
            var Request = db.JobRequest.FirstOrDefault(x => x.JobRequestId.ToString() == Id);
            var maintenanceCenter = db.MaintenanceCenter.FirstOrDefault(x => x.MaintenanceCenterID == Request.MaintenanceCenterId);
            var fleet = db.Fleets.FirstOrDefault(x => x.PlateNumber == Request.LicensePlate || x.SerialNo == Request.LicensePlate);

            if (Request != null && Request.IsOnlineApproved)
            {
                ModelState.AddModelError(String.Empty, "You Can Not Manipulate This Record: It is Already Approved");
            }
            if (Request != null && !Request.IsSendForApproval)
            {
                ModelState.AddModelError(String.Empty, "You Can Not Manipulate This Record: Record is Not Send Approval");
            }
            if (ModelState.IsValid)
            {
                if (Request != null/* && fleet != null*/)
                {

                    if (model.Status == ApprovalStatuses.Approve)
                    {
                        var FetchSetting = db.RequestToInspections.FirstOrDefault();
                        Request.IsOnlineApproved = true;
                        Request.OnlineApprovedBy = User.Identity.Name;
                        Request.KMReading = model.KMReading;
                        Request.GPSInfo = model.GPSInfo;
                        Request.OnlineApprovedTime = DateTime.Now;
                        Request.JobOrderStatus = JobOrderStatus.Progress;
                        Notify.NotifyUser(new NotifModels { DeadLine = DateTime.Now, Message = "Request with No " + Request.Num + " Approved ", Title = " Approved Job Request ", URL = Url.Action("Index", "JobRequest", new { area = "FleetManagment" }) });


                        Request.Status = ApprovalStatuses.Approve.ToString();

                        db.JobRequest.Attach(Request);
                        db.Entry(Request).State = EntityState.Modified;
                        db.SaveChanges();
                        var maintenanceStage = new MaintenanceStage();
                        maintenanceStage.CreatedBy = User.Identity.Name;
                        maintenanceStage.DateCreated = DateTime.Now;
                        if (FetchSetting == null || !FetchSetting.GoToInspection)
                        {
                            maintenanceStage.Description = "Maintenance request approved and go to department approval";
                        }
                        else
                        {
                            maintenanceStage.Description = "Maintenance request approved and go to department approval";
                        }
                        maintenanceStage.JobRequestId = Request.JobRequestId.ToString();
                        db.MaintenanceStage.Add(maintenanceStage);
                        db.SaveChanges();
                    }
                    if (model.Status == ApprovalStatuses.Reject)
                    {

                        if (Request != null)
                        {

                            Request.IsSendForApproval = false;
                            Request.IsOnlineApproved = false;
                            Request.Status = MaintenanceConst.WaitingAdminstrative;
                            db.JobRequest.Attach(Request);
                            db.Entry(Request).State = EntityState.Modified;
                            db.SaveChanges();
                            var maintenanceStage = new MaintenanceStage();
                            maintenanceStage.CreatedBy = User.Identity.Name;
                            maintenanceStage.DateCreated = DateTime.Now;
                            maintenanceStage.Description = "Maintenance request Rejected";
                            maintenanceStage.JobRequestId = Request.JobRequestId.ToString();
                            db.MaintenanceStage.Add(maintenanceStage);
                            db.SaveChanges();
                        }
                    }
                    var adminApproval = new AdministrativeJobApproval();
                    adminApproval.AdministrativeJobId = Request.JobRequestId;
                    adminApproval.Status = model.Status;
                    adminApproval.CreatedBy = User.Identity.Name;
                    adminApproval.DateCreated = DateTime.Now;
                    db.AdministrativeJobApproval.Add(adminApproval);
                    db.SaveChanges();
                }
            }
            return Json(new[] {model}.ToDataSourceResult(request,ModelState));
        }
        

        public ActionResult Admin_Read([DataSourceRequest] DataSourceRequest request, string Id)
        {
            var Admin = new List<AdministrativeJobApprovalVM>();
            var Request = db.JobRequest.Where(x => x.JobRequestId.ToString() == Id).FirstOrDefault();
            Guid JId = Guid.Parse(Id);
            if (Request != null)
            {

                //Admin =
                //    _AdministrativeApprovalService.GetAll()
                //        .Where(x => x.AdministrativeJobId.ToString() == Id)
                //        .ToList();
                Admin =
                       db.AdministrativeJobApproval
                           .Where(x => x.AdministrativeJobId.ToString() == Id).Select(s => new AdministrativeJobApprovalVM
                           {
                               AdministrativeJobId = JId,
                               DateCreated = s.DateCreated,
                               CreatedBy = s.CreatedBy,
                               Status = s.Status,
                               Remark=s.Remark,
                                // Type = Request.IsExternal ? "EXTERNAL" : "INTERNAL",

                           })
                           .ToList();
                //if (Request.IsSendForApproval && !Request.IsOnlineApproved)
                //{



                //    var adminApproval = new AdministrativeJobApprovalVM();
                //    adminApproval.AdministrativeJobApprovalID = 0;
                //    adminApproval.AdministrativeJobId = Guid.NewGuid();
                //    adminApproval.Status = ApprovalStatuses.Pending;
                //    adminApproval.Remark = string.Empty;
                //    adminApproval.CreatedBy = User.Identity.Name;
                //    adminApproval.DateCreated = DateTime.Now;

                //    Admin.Add(adminApproval);

                //}
            }
            return Json(Admin.ToDataSourceResult(request));
        }
        public ActionResult JobRequest_Create([DataSourceRequest] DataSourceRequest request, JobRequest JobRequest)
        {
            if (JobRequest.Source == JobRequestSource.CompanyVehicle_Or_Machine && JobRequest.RequesterId == 0)
            {
                ModelState.AddModelError(string.Empty, "Please Select Requestor");
                return Json(new[] { JobRequest }.ToDataSourceResult(request, ModelState));
            }
            if (JobRequest.Source == JobRequestSource.ExternalVehicle_Or_Machine)
            {
                ModelState.Remove("RequesterId");
            }
                if (JobRequest.LicensePlate == null)
            {
                ModelState.AddModelError(string.Empty, "Please Select Plate No/Serial No");
                return Json(new[] { JobRequest }.ToDataSourceResult(request, ModelState));
            }
            ModelState.Remove("JobRequestID");
           
            ModelState.Remove("EquipmentInformationId");
            IFleetService _FleetService = new FleetService();
            IEquipmentIdentityService _EquipmentIdentityService = new EquipmentIdentityService();
            string EquipmentType = string.Empty;

            //Fleets fleet = _FleetService.GetAll().Where(x => x.FleetsID == JobRequest.FleetsID).FirstOrDefault();
            //if (fleet != null)
            //{
            //EquipmentIdentity Type = _EquipmentIdentityService.GetById(fleet.EquipmentIdentityID);

            //if (Type != null)
            //{
            //    EquipmentType = Type.EquipmentCategoryName;
            //}
            #region data 
            //if (JobRequest.RequesterId == 0)
            //{
            //    ModelState.AddModelError("requester", "Please select requestor");
            //}
            //ModelState.Remove("RequesterId");
            if (JobRequest.RequesterId != 0)
            {
                var placement = db.Placements.FirstOrDefault(x => x.EmployeeId == JobRequest.RequesterId && x.isCurrent);
                if (placement != null)
                {
                    JobRequest.OrgStructureId = placement.OrgStructureId;
                    JobRequest.BranchId = placement.BranchId;
                    JobRequest.BusinessUnitId = placement.BusinessUnitId;
                }
                else
                {
                    ModelState.AddModelError("placement", "Employee has not current placemnt");
                }
            }
            //if (JobRequest.Source == JobRequestSource.ExternalCustomer)
            //{
            //    var exVehicle = db.ExternalCustomerVehicleRegistration.FirstOrDefault(x => x.PlateNumber == JobRequest.LicensePlate || x.SerialNo == JobRequest.LicensePlate);
            //     if(exVehicle!=null)
            //    {
            //        JobRequest.EquipmentName = db.EquipmentName.FirstOrDefault(x => x.EquipmentNameID == exVehicle.EquipmentNameID)?.Name ?? "";
            //    }
            //}

            JobRequest.CreatedAtBranchId = UserInformationHelper.GetUserDefaultBranchId(User.Identity.Name);
            //JobRequest.CreatedAtBusinessUnitId = UserInformationHelper.GetUserDefaultBusinessUnitId(User.Identity.Name);
            #endregion
            JobRequest.JobRequestId = Guid.NewGuid();
            JobRequest.Source = JobRequest.Source;
            //JobRequest.EquipmentName = fleet.PlateNumber + " - " + fleet.UnitNum;
            JobRequest.EquipmentType = EquipmentType;
            //JobRequest.Model = fleet.Model;
            JobRequest.IsPM = JobRequest.IsPM;
           // JobRequest.KMReading = JobRequest.KMReading;
            //JobRequest.GPSInfo = JobRequest.GPSInfo;
            JobRequest.Remark = JobRequest.Remark;
            JobRequest.FromBranchId = JobRequest.FromBranchId;
            JobRequest.EquipmentInformationId = JobRequest.EquipmentInformationId;
            JobRequest.Status = MaintenanceConst.Pending;
            JobRequest.JobOrderStatus = JobOrderStatus.None;
            //JobRequest.ProjectName = fleet.Location;
            JobRequest.Odometer = JobRequest.Odometer;
            JobRequest.RequestNumber = JobRequest.RequestNumber;
            //JobRequest.OperatorName = fleet.OperatorName;
            //JobRequest.AssetNum = fleet.UnitNum;
            JobRequest.CreatedBy = User.Identity.Name;
            JobRequest.DateCreated = DateTime.Now;
            JobRequest.OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name);
            //if(JobRequest.Source == JobRequestSource.Internal)
            //{
            //    var eqt = db.EquipmentInformation.FirstOrDefault(w => w.LicensePlate == JobRequest.LicensePlate);
            //    if(eqt != null)
            //    {
            //        JobRequest.EquipmentInformationId = eqt.EquipmentInformationId;
            //    }
            //}
            db.JobRequest.Add(JobRequest);
            db.SaveChanges();
            //}
            return Json(new[] { JobRequest }.ToDataSourceResult(request, ModelState));
        }

        public ActionResult JobRequest_Update([DataSourceRequest] DataSourceRequest request, JobRequest JobRequest)
        {

            ModelState.Remove("JobRequestID");
            ModelState.Remove("EquipmentInformationId");
            IFleetService _FleetService = new FleetService();
            IEquipmentIdentityService _EquipmentIdentityService = new EquipmentIdentityService();
            string EquipmentType = string.Empty;

            //Fleets fleet = _FleetService.GetAll().Where(x => x.FleetsID == JobRequest.FleetsID).FirstOrDefault();
            //if (fleet != null)
            //{
            //    EquipmentIdentity Type = _EquipmentIdentityService.GetById(fleet.EquipmentIdentityID);

            //    if (Type != null)
            //    {
            //        EquipmentType = Type.EquipmentCategoryName;
            //    }

            //JobRequest.Source = JobRequest.Source;
            //JobRequest.EquipmentName = fleet.PlateNumber + " - " + fleet.UnitNum;
            //JobRequest.EquipmentType = EquipmentType;
            //JobRequest.Model = fleet.Model;
            //JobRequest.IsPM = JobRequest.IsPM;
            //JobRequest.Remark = JobRequest.Remark;
            //JobRequest.FleetsID = fleet.FleetsID;
            //JobRequest.Status = MaintenanceConst.Pending;
            //JobRequest.ProjectName = fleet.Location;
            //JobRequest.Odometer = fleet.CurentOdoMeter;
            //JobRequest.RequestNumber = JobRequest.RequestNumber;
            //JobRequest.OperatorName = fleet.OperatorName;
            //JobRequest.AssetNum = fleet.UnitNum;
            if (JobRequest.Source == JobRequestSource.CompanyVehicle_Or_Machine)
            {
                //var eqt = db.EquipmentInformation.FirstOrDefault(w => w.LicensePlate == JobRequest.LicensePlate);
                //if (eqt != null)
                //{
                //    JobRequest.EquipmentInformationId = eqt.EquipmentInformationId;
                //}
            }
            #region data 
            if (JobRequest.RequesterId == 0)
            {
                ModelState.AddModelError("requester", "Please select requestor");
            }
            if (JobRequest.RequesterId != 0)
            {
                var placement = db.Placements.FirstOrDefault(x => x.EmployeeId == JobRequest.RequesterId && x.isCurrent);
                if (placement != null)
                {
                    JobRequest.OrgStructureId = placement.OrgStructureId;
                    JobRequest.BranchId = placement.BranchId;
                    JobRequest.BusinessUnitId = placement.BusinessUnitId;
                }
                else
                {
                    ModelState.AddModelError("placement", "Employee has not current placemnt");
                }
            }
            #endregion
            JobRequest.ModifiedBy = User.Identity.Name;
            JobRequest.LastModified = DateTime.Now;
            JobRequest.OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name);

            db.JobRequest.Attach(JobRequest);
            db.Entry(JobRequest).State = EntityState.Modified;
            db.SaveChanges();

            //}
            return Json(new[] { JobRequest }.ToDataSourceResult(request));
        }

        public ActionResult JobRequest_Destroy([DataSourceRequest] DataSourceRequest request, JobRequest JobRequest)
        {
            ModelState.Remove("JobRequestID");
            ModelState.Remove("EquipmentInformationId");

            var req = db.JobRequest.Find(JobRequest.JobRequestId);

            db.JobRequest.Attach(req);
            db.JobRequest.Remove(req);
            db.SaveChanges();

            return Json(new[] { JobRequest }.ToDataSourceResult(request));
        }


        public ActionResult SendForOnlineApproval(string Id)
        {
            JobRequest JobRequest = db.JobRequest.Where(x => x.JobRequestId.ToString() == Id).FirstOrDefault();
            // if(JobRequest!=null&&JobRequest.IsSentBackToReception==true)
            //{
            //    var FetchReception = db.VehicleReceptionForm.FirstOrDefault(x => x.VehicleReceptionFormId == JobRequest.VeheicleReceptionFormId);
            //    if(FetchReception.IssentToBackToJobRequest!=true)
            //    {
            //        ModelState.AddModelError("Reception needs to be approved", "Wait,Request not sent Back from Reception");
            //    }
            //}
            if (JobRequest != null)
            {
                JobRequest.Status = MaintenanceConst.WaitingAdminstrative;
                JobRequest.IsSendForApproval = true;
                JobRequest.SendForApprovalBy = User.Identity.Name;
                JobRequest.SendForApprovalTime = DateTime.Now;
                var JobCauses = db.JobCauses.Where(x => x.OrderId.ToString() == Id).ToList();
                if (JobCauses.Any())
                {
                    if (JobRequest != null)
                    {

                        db.JobRequest.Attach(JobRequest);
                        db.Entry(JobRequest).State = EntityState.Modified;
                        db.SaveChanges();
                    }
                }


                else
                {

                    return Json(" Add Cause For Your Request !", JsonRequestBehavior.AllowGet);
                }
            }
            return Json(" Job Request Sent For Approval successfully !", JsonRequestBehavior.AllowGet);

        }
        public JsonResult SendToReception(string Id)
        {
            JobRequest JobRequest = db.JobRequest.Where(x => x.JobRequestId.ToString() == Id).FirstOrDefault();
            if (JobRequest != null)
            {
               // JobRequest.Status = MaintenanceConst.WaitingAdminstrative;
               
                var JobCauses = db.JobCauses.Where(x => x.OrderId.ToString() == Id).ToList();
                if (JobCauses.Any())
                {
                    if (JobRequest != null)
                    {

                       
                        db.Entry(JobRequest).State = EntityState.Modified;
                        db.SaveChanges();
                    }
                    foreach(var cause in JobCauses)
                    {
                        cause.ShowOnReception = true;

                        db.Entry(cause).State = EntityState.Modified;

                    }
                    var FetchReceception = db.VehicleReceptionForm.FirstOrDefault(x => x.VehicleReceptionFormId == JobRequest.VeheicleReceptionFormId);
                      if(FetchReceception!=null)
                    {
                        FetchReceception.FromRequest = true;
                        db.Entry(FetchReceception).State = EntityState.Modified;
                        db.SaveChanges();
                    }
                    JobRequest.IsSentBackToReception = true;
                    db.Entry(JobRequest).State = EntityState.Modified;
                    db.SaveChanges();
                    var formattedData = new
                    {
                        Message = "Approved Successefuly.",
                        Status = "OK"
                    };
                    return Json(formattedData, JsonRequestBehavior.AllowGet);
                }


                else
                {

                    var formattedData = new
                    {
                        Message = "Add causes first",
                        Status = "NOTOK"
                    };
                    return Json(formattedData, JsonRequestBehavior.AllowGet);
                }
            }
            return Json("Record Not Found",JsonRequestBehavior.AllowGet);

        }

        public ActionResult VoidJobRequest(string id)
        {
            var jobRequest = db.JobRequest.Where(q => q.JobRequestId.ToString() == id && q.Status == ApprovalStatuses.Approve.ToString()).FirstOrDefault();
            if (jobRequest != null)
            {
                var jobOrder = db.JobOrder.Where(q => q.Referance == jobRequest.Num && (q.Status == MaintenanceConst.Pending || q.Status == MaintenanceConst.Open || q.Status == MaintenanceConst.WaitingApproval))
                    .FirstOrDefault();

                db.JobRequest.Attach(jobRequest);
                db.JobOrder.Remove(jobOrder);
                db.SaveChanges();
            }
            return Json(jobRequest, JsonRequestBehavior.AllowGet);
        }

        //public ActionResult ApproveJobRequest(Guid id)
        //{
        //    var request = new DataSourceRequest();
        //    string Odometer = string.Empty;
        //    string EquipmentType = string.Empty;
        //    string AssetNum = string.Empty;
        //    string PlateNum = string.Empty;
        //    Guid EquipmentTypeId = Guid.Empty;
        //    //  var model = db.AdministrativeJobApproval.Find(id);

        //    var Request = db.JobRequest.FirstOrDefault(x => x.JobRequestId == id);
        //    var maintenanceCenter = db.MaintenanceCenter.FirstOrDefault(x => x.MaintenanceCenterID == Request.MaintenanceCenterId);
        //    var fleet = db.Fleets.FirstOrDefault(x => x.PlateNumber == Request.LicensePlate || x.SerialNo == Request.LicensePlate);
        //    if (Request != null/* && fleet != null*/)
        //    {
        //        var FetchSetting = db.RequestToInspections.FirstOrDefault();
        //        if (FetchSetting==null)
        //        {

                   
        //                var JobOrder = new JobOrder();

        //                JobOrder.JobOrderID = Guid.NewGuid();
        //                JobOrder.EquipmentInformationId = Request.EquipmentInformationId == null ? Guid.Empty : Request.EquipmentInformationId.Value;
        //                //JobOrder.ProjectName = Request.ProjectName;
        //                JobOrder.CurrentFuel = Request.FuelAmount;
        //                JobOrder.LicensePlate = Request.LicensePlate;
        //                JobOrder.FleetsID = fleet?.FleetsID ?? Guid.Empty;
        //                JobOrder.EquipmentName = Request.EquipmentName;
        //                JobOrder.OperatorName = Request.OperatorName;
        //                JobOrder.AssetNum = AssetNum;
        //                JobOrder.Referance = Request.Num;
        //                JobOrder.IsPM = Request.IsPM;
        //                JobOrder.Odometer = Request.Odometer;
        //                JobOrder.EquipmentType = EquipmentType;
        //                //JobOrder.EquipmentTypeId = EquipmentTypeId;
        //                JobOrder.MaintenanceCenter = maintenanceCenter.Name; // just name
        //                JobOrder.MaintenanceCenterId = Request.MaintenanceCenterId; // Added Field to track maintenanceCenter
        //                JobOrder.PercentCompleted = string.Empty;
        //                JobOrder.Odometer = Request.Odometer;
        //                JobOrder.InspectorComments = string.Empty;
        //                JobOrder.DateCompleted = DateTime.Now;
        //                JobOrder.DateCreated = DateTime.Now;
        //                JobOrder.LabourCost = 0;
        //                JobOrder.SpareCost = 0;
        //                JobOrder.IsExternal = Request.Source == JobRequestSource.ExternalVehicle ? true : false;
        //                JobOrder.DateIssued = DateTime.Now;
        //                JobOrder.Type = string.Empty;
        //                JobOrder.EquipmentNo = PlateNum;
        //                JobOrder.InspectedBy = Request.Requester;
        //                JobOrder.Status = MaintenanceConst.Pending;
        //                //JobOrder.Site = Request.ProjectName;
        //                JobOrder.SendForApprovalTime = DateTime.Now;
        //                JobOrder.OnlineApprovedTime = DateTime.Now;
        //                JobOrder.IsSentToWorkShop = false;
        //                JobOrder.IsSubmittedToServiceCenter = false;
        //                JobOrder.CreatedBy = User.Identity.Name;
        //                JobOrder.OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name);
        //                JobOrder.OrgStructureId = Request.OrgStructureId;
        //                JobOrder.BranchId = Request.BranchId;
        //                JobOrder.BusinessUnitId = Request.BusinessUnitId;
        //                JobOrder.RequesterId = Request.RequesterId;
        //                db.JobOrder.Add(JobOrder);
        //                db.SaveChanges();

        //                Fleet.Status = MaintenanceConst.OnMaintenance;
        //                Fleet.CurentOdoMeter = Request.Odometer;

        //                _FleetService.Update(Fleet);
        //            }
        //            Request.IsOnlineApproved = true;
        //        Request.OnlineApprovedBy = User.Identity.Name;
        //        Request.OnlineApprovedTime = DateTime.Now;
        //        Request.JobOrderStatus = JobOrderStatus.Progress;
        //        Notify.NotifyUser(new NotifModels { DeadLine = DateTime.Now, Message = "Request with No " + Request.Num + " Approved ", Title = " Approved Job Request ", URL = Url.Action("Index", "JobRequest", new { area = "FleetManagment" }) });

        //        // }
        //        //if (model.Status == ApprovalStatuses.Reject)
        //        //{

        //        //    Request.IsSendForApproval = false;

        //        //}
        //        Request.Status = ApprovalStatuses.Approve.ToString();

        //        db.JobRequest.Attach(Request);
        //        db.Entry(Request).State = EntityState.Modified;
        //        db.SaveChanges();




        //        var adminApproval = new AdministrativeJobApproval();
        //        adminApproval.AdministrativeJobId = Request.JobRequestId;
        //        adminApproval.Status = ApprovalStatuses.Approve;
        //        //  adminApproval.Remark = model.Remark;
        //        adminApproval.CreatedBy = User.Identity.Name;
        //        adminApproval.DateCreated = DateTime.Now;
        //        db.AdministrativeJobApproval.Add(adminApproval);
        //        db.SaveChanges();
        //    }



        //    //}

        //    //catch (Exception e)
        //    //{
        //    //    return Json(e.Message, JsonRequestBehavior.AllowGet);

        //    //}
        //    var formattedData = new
        //    {
        //        Message = "Approved Successefuly.",
        //        Status = "Approved"
        //    };
        //    return Json(formattedData, JsonRequestBehavior.AllowGet);
        //}
        public ActionResult Stage_Read([DataSourceRequest] DataSourceRequest request, string Id,string Text)
        {
            var maintenanceStage = db.MaintenanceStage.Where(x => x.JobRequestId == Id);
            if (Text == "FromJob")
            {
                maintenanceStage = db.MaintenanceStage.Where(x => x.ServiceCenterJobId == Id);
            }
            DataSourceResult result = maintenanceStage.ToDataSourceResult(request, stage => new
            {
               JobRequestId=stage.JobRequestId,
               MaintenanceStageId=stage.MaintenanceStageId,
               ServiceCenterJobId=stage.ServiceCenterJobId,
               Description=stage.Description,
               CreatedBy=stage.CreatedBy,
               DateCreated=stage.DateCreated,
               LastModified=stage.LastModified,
               ModifiedBy = stage.ModifiedBy
            });
            return Json(result, JsonRequestBehavior.AllowGet);
        }
        public ActionResult ApproveJobRequest(Guid id)
        {
            var request = new DataSourceRequest();
            // var jobRequest = db.JobRequest.Find(id);

            //try
            //{

            string Odometer = string.Empty;
            string EquipmentType = string.Empty;
            string AssetNum = string.Empty;
            string PlateNum = string.Empty;
            Guid EquipmentTypeId = Guid.Empty;
            //  var model = db.AdministrativeJobApproval.Find(id);

            var Request = db.JobRequest.FirstOrDefault(x => x.JobRequestId == id);
            var maintenanceCenter = db.MaintenanceCenter.FirstOrDefault(x => x.MaintenanceCenterID == Request.MaintenanceCenterId);
            var fleet = db.Fleets.FirstOrDefault(x => x.PlateNumber == Request.LicensePlate || x.SerialNo == Request.LicensePlate);

            if (Request != null/* && fleet != null*/)
            {

                //if (model.Status == ApprovalStatuses.Approve)
                //{
                var FetchSetting = db.RequestToInspections.FirstOrDefault();
                if (FetchSetting==null||!FetchSetting.GoToInspection)
                {
                    var JobOrder = new JobOrder();

                    JobOrder.JobOrderID = Guid.NewGuid();
                    JobOrder.EquipmentInformationId = Request.EquipmentInformationId == null ? Guid.Empty : Request.EquipmentInformationId.Value;
                    //JobOrder.ProjectName = Request.ProjectName;
                    JobOrder.CurrentFuel = Request.FuelAmount;
                    JobOrder.LicensePlate = Request.LicensePlate;
                    JobOrder.FleetsID = fleet?.FleetsID ?? Guid.Empty;
                    JobOrder.EquipmentName = Request.EquipmentName;
                    JobOrder.OperatorName = Request.OperatorName;
                    JobOrder.AssetNum = AssetNum;
                    JobOrder.Referance = Request.Num;
                    JobOrder.IsPM = Request.IsPM;
                    JobOrder.Odometer = Request.Odometer;
                    JobOrder.EquipmentType = EquipmentType;
                    //JobOrder.EquipmentTypeId = EquipmentTypeId;
                    JobOrder.MaintenanceCenter = maintenanceCenter.Name; // just name
                    JobOrder.MaintenanceCenterId = maintenanceCenter.MaintenanceCenterID;
                    //JobOrder.MaintenanceCenterId = Request.MaintenanceCenterId; // Added Field to track maintenanceCenter
                    JobOrder.PercentCompleted = string.Empty;
                    JobOrder.Odometer = Request.Odometer;
                    JobOrder.InspectorComments = string.Empty;
                    JobOrder.DateCompleted = DateTime.Now;
                    JobOrder.DateCreated = DateTime.Now;
                    JobOrder.LabourCost = 0;
                    JobOrder.SpareCost = 0;
                    JobOrder.IsExternal = Request.Source == JobRequestSource.ExternalVehicle_Or_Machine ? true : false;
                    JobOrder.DateIssued = DateTime.Now;
                    JobOrder.Type = string.Empty;
                    JobOrder.EquipmentNo = PlateNum;
                    JobOrder.InspectedBy = Request.Requester;
                    JobOrder.Status = MaintenanceConst.Pending;
                    //JobOrder.Site = Request.ProjectName;
                    JobOrder.SendForApprovalTime = DateTime.Now;
                    JobOrder.OnlineApprovedTime = DateTime.Now;
                    JobOrder.IsSentToWorkShop = false;
                    JobOrder.IsSubmittedToServiceCenter = false;
                    JobOrder.CreatedBy = User.Identity.Name;
                    JobOrder.OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name);
                    JobOrder.OrgStructureId = Request.OrgStructureId;
                    JobOrder.BranchId = Request.BranchId;
                    JobOrder.BusinessUnitId = Request.BusinessUnitId;
                    JobOrder.RequesterId = Request.RequesterId;
                    db.JobOrder.Add(JobOrder);
                    db.SaveChanges();
                }


                Request.IsOnlineApproved = true;
                Request.OnlineApprovedBy = User.Identity.Name;
                Request.OnlineApprovedTime = DateTime.Now;
                Request.JobOrderStatus = JobOrderStatus.Progress;
                Notify.NotifyUser(new NotifModels { DeadLine = DateTime.Now, Message = "Request with No " + Request.Num + " Approved ", Title = " Approved Job Request ", URL = Url.Action("Index", "JobRequest", new { area = "FleetManagment" }) });

               
                Request.Status = ApprovalStatuses.Approve.ToString();

                db.JobRequest.Attach(Request);
                db.Entry(Request).State = EntityState.Modified;
                db.SaveChanges();




                var adminApproval = new AdministrativeJobApproval();
                adminApproval.AdministrativeJobId = Request.JobRequestId;
                adminApproval.Status = ApprovalStatuses.Approve;
                //  adminApproval.Remark = model.Remark;
                adminApproval.CreatedBy = User.Identity.Name;
                adminApproval.DateCreated = DateTime.Now;
                db.AdministrativeJobApproval.Add(adminApproval);
                db.SaveChanges();

               
            }


            var formattedData = new
            {
                Message = "Approved Successefuly.",
                Status = "Approved"
            };
            return Json(formattedData, JsonRequestBehavior.AllowGet);
        }
        public ActionResult RejectJobRequest(Guid id)

        {
            var request = new DataSourceRequest();
            // var jobRequest = db.JobRequest.Find(id);

            try
            {

                string Odometer = string.Empty;
                string EquipmentType = string.Empty;
                string AssetNum = string.Empty;
                string PlateNum = string.Empty;
                Guid EquipmentTypeId = Guid.Empty;

                var Request = db.JobRequest.Where(x => x.JobRequestId == id).FirstOrDefault();
                if (Request != null)
                {

                    Request.IsSendForApproval = false;
                    Request.IsOnlineApproved = false;

                    Request.Status = MaintenanceConst.WaitingAdminstrative;
                    db.JobRequest.Attach(Request);
                    db.Entry(Request).State = EntityState.Modified;
                    db.SaveChanges();
                    var adminApproval = new AdministrativeJobApproval();

                    adminApproval.AdministrativeJobId = Request.JobRequestId;
                    adminApproval.Status = ApprovalStatuses.Reject;
                    // adminApproval.Remark = model.Remark;
                    adminApproval.CreatedBy = User.Identity.Name;
                    adminApproval.DateCreated = DateTime.Now;

                    db.AdministrativeJobApproval.Add(adminApproval);
                    db.SaveChanges();

                }
            }

            catch (Exception e)
            {
                return Json(e.Message, JsonRequestBehavior.AllowGet);

            }
            var formattedData = new
            {
                Message = "Rejected Successefuly.",
                Status = "Rejected"
            };
            return Json("Rejected Successefuly.", JsonRequestBehavior.AllowGet);
        }


        public string GetJobStatus(string Id)
        {

            JobRequest JobRequests = db.JobRequest.Where(j => j.JobRequestId.ToString() == Id && (j.IsOnlineApproved == true || j.IsSendForApproval == true)).FirstOrDefault();
            if (JobRequests != null)
            {
                return JobRequests.Status;
            }

            return "Pending";


        }
        public JsonResult Create_JobOrder(string id)
        {
            var request = db.JobRequest.FirstOrDefault(x => x.JobRequestId.ToString() == id);
            var maintenanceCenter = db.MaintenanceCenter.FirstOrDefault(x => x.MaintenanceCenterID == request.MaintenanceCenterId);
            if (request != null)
            {
                var jobOrder = new JobOrder
                {
                    JobOrderID = Guid.NewGuid(),
                    EquipmentInformationId = request.EquipmentInformationId ?? Guid.Empty,
                    CurrentFuel = request.FuelAmount,
                    LicensePlate = request.LicensePlate,
                    FleetsID = db.Fleets.FirstOrDefault(x =>
                        x.PlateNumber == request.LicensePlate || x.SerialNo == request.LicensePlate)?.FleetsID ?? Guid.Empty,
                    EquipmentName = request.EquipmentName,
                    OperatorName = request.OperatorName,
                    AssetNum = string.Empty, // TODO: set if needed
                    Referance = request.Num,
                    IsPM = request.IsPM,
                    Odometer = request.Odometer,
                    EquipmentType = string.Empty, // TODO: set if needed
                   MaintenanceCenter = maintenanceCenter.Name, // just name
                   MaintenanceCenterId = maintenanceCenter.MaintenanceCenterID,
                // MaintenanceCenterId=
                PercentCompleted = string.Empty,
                    InspectorComments = string.Empty,
                    DateCompleted = DateTime.Now,
                    DateCreated = DateTime.Now,
                    LabourCost = 0,
                    SpareCost = 0,
                    IsExternal = request.Source == JobRequestSource.ExternalVehicle_Or_Machine,
                    DateIssued = DateTime.Now,
                    Type = string.Empty,
                    EquipmentNo = string.Empty,
                    InspectedBy = request.Requester,
                    Status = MaintenanceConst.Pending,
                    SendForApprovalTime = DateTime.Now,
                    OnlineApprovedTime = DateTime.Now,
                    IsSentToWorkShop = false,
                    IsSubmittedToServiceCenter = false,
                    CreatedBy = User.Identity.Name,
                    OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                    BranchId = request.BranchId,
                    BusinessUnitId = request.BusinessUnitId,
                    OrgStructureId = request.OrgStructureId,
                    CreatedAtBranchId = request.CreatedAtBranchId,
                    CreatedAtBusinessUnitId = request.CreatedAtBusinessUnitId,
                    RequesterId = request.RequesterId,
                    IsInsured = request.HasInsurance
                };
                request.CreateJobOrder = true;
                db.Entry(request).State = EntityState.Modified;                
                db.JobOrder.Add(jobOrder);
                db.SaveChanges();

                return Json(new
                {
                    Message = "Job Order Created Successfully.",
                    Status = "Created"
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                Message = "Job Request not found.",
                Status = "Failed"
            }, JsonRequestBehavior.AllowGet);
        }
        public JsonResult EquipmentNameReturn(string plateNo,bool isExCustomer)
        {
            
            var fleet = db.Fleets.FirstOrDefault(x => x.PlateNumber == plateNo || x.SerialNo == plateNo);
            //var equip = db.EquipmentInformation.FirstOrDefault(x => x.LicensePlate == plateNo);
            if (fleet != null && !isExCustomer)
            {
                var equipmentName = db.EquipmentName.FirstOrDefault(x => x.EquipmentNameID == fleet.EquipmentNameID);
                var data = new
                {
                    EquipmentName = equipmentName.Name
                };
                return Json(data, JsonRequestBehavior.AllowGet);
            }
            else if (isExCustomer)
            {
                var exFleet = db.ExternalCustomerVehicleRegistration.FirstOrDefault(x => x.PlateNumber == plateNo || x.SerialNo == plateNo);
                if (exFleet != null)
                {
                    var equipmentName = db.EquipmentName.FirstOrDefault(x => x.EquipmentNameID == exFleet.EquipmentNameID);
                    var data = new
                    {
                        EquipmentName = equipmentName.Name
                    };
                    return Json(data, JsonRequestBehavior.AllowGet);
                }
            }
            else
            {
                var equip = db.EquipmentInformation.FirstOrDefault(x => x.LicensePlate == plateNo);
                var data = new
                {
                    EquipmentName = equip?.GroupName ?? ""
                };
                return Json(data, JsonRequestBehavior.AllowGet);
            }
            return Json("Not assigned", JsonRequestBehavior.AllowGet);

        }
        [AuthorizeRoles(MaintenanceRoles.MaintenanceVoid)]
        public ActionResult MakeVoid(string Id)
        {
            Guid.TryParse(Id, out Guid requestId);
            var jobRequest = db.JobRequest.Find(requestId);
            if (jobRequest == null) return RedirectToAction("Index");
            var jobOrder = db.JobOrder.FirstOrDefault(x => x.Referance == jobRequest.Num);
            if (jobOrder != null)
            {
                var jobDetail = db.JobOrderDetail.FirstOrDefault(x => x.JobOrderID == jobOrder.JobOrderID);
                if (jobDetail != null)
                {
                    db.JobOrderDetail.Remove(jobDetail);
                    db.SaveChanges();
                }
            }


            var requestApproval = db.AdministrativeJobApproval.Where(x => x.AdministrativeJobId == requestId);
            db.AdministrativeJobApproval.RemoveRange(requestApproval);

            jobRequest.Status = MaintenanceConst.Editing;
            jobRequest.IsOnlineApproved = false;
            jobRequest.IsSendForApproval = false;
            db.Entry(jobRequest).State = EntityState.Modified;
            db.SaveChanges();

            return RedirectToAction("Index");
        }
        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}