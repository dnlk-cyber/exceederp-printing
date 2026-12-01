
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Core.Domain.Maintenance;
using ExceedERP.DataAccess.Context;
using ExceedERP.Helpers.Common;

namespace ExceedERP.Web.Areas.Maintenance.Controllers
{
    public class ExternalCustomerVehicleRegistrationsController : Controller
    {
        private readonly ExceedDbContext db = new ExceedDbContext();
        private readonly CacheData CacheData = new CacheData();

        public ActionResult Index()
        {
            var equitsCats = CacheData.GetEquipmentIdentityCaches().Select(
        i => new
        {
            Name = i.Name,
            Id = i.Id
        }).AsQueryable();
            var equipSubCats = CacheData.GetEquipmentTypeCaches().Select(
        i => new
        {
            Name = i.Name,
            Id = i.Id
        }).AsQueryable();
            var equipSubCatNames = CacheData.GetEquipmentNameCaches().Select(
        i => new
        {
            Name = i.Name,
            Id = i.Id
        }).AsQueryable();
            ViewData["EquipmentCategorys"] = equitsCats;
            ViewData["EquipmentSubCategorys"] = equipSubCats;
            ViewData["EquipmentNames"] = equipSubCatNames;
            return View();
        }

        // READ
        public ActionResult Read(
            [DataSourceRequest] DataSourceRequest request)
        {
            var records = db.ExternalCustomerVehicleRegistration;
               DataSourceResult result=records.ToDataSourceResult(request,x=>new
                {
                    ExternalCustomerVehicleRegistrationId =
                        x.ExternalCustomerVehicleRegistrationId,

                    EquipmentIdentityID = x.EquipmentIdentityID,
                    EquipmentTypeID = x.EquipmentTypeID,
                    EquipmentNameID = x.EquipmentNameID,
                    EquipmentName = x.EquipmentName,
                    Condition = x.Condition,
                    EngineModel = x.EngineModel,
                    VehicleReceptionFormId = x.VehicleReceptionFormId,
                    OperatorName = x.OperatorName,
                    EngineManufacturer = x.EngineManufacturer,
                    Model = x.Model,
                    IsReturned = x.IsReturned,
                    Color = x.Color,
                    TyreSize = x.TyreSize,
                    PlateNumber = x.PlateNumber,
                    EngineNumber = x.EngineNumber,
                    IsOnlineApproved = x.IsOnlineApproved,
                    IsSendForApproval = x.IsSendForApproval,
                    CreatedBy = x.CreatedBy,
                    ModifiedBy = x.ModifiedBy,
                    IFRSCondition = x.IFRSCondition,
                    ChasisNumber = x.ChasisNumber,
                    CurentOdoMeter = x.CurentOdoMeter,
                    LastMaintenanceOdometer = x.LastMaintenanceOdometer,
                    SerialNo = x.SerialNo,
                    ApprovalStatus = x.ApprovalStatus
                });

            return Json(result,
                JsonRequestBehavior.AllowGet);
        }

        // CREATE
        [HttpPost]
        public ActionResult Create([DataSourceRequest] DataSourceRequest request,ExternalCustomerVehicleRegistration externalVehicleReg)
        {
            
                // Check duplicate Plate Number
                if (!string.IsNullOrWhiteSpace(externalVehicleReg.PlateNumber) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.PlateNumber.ToLower() == externalVehicleReg.PlateNumber.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "PlateNumber",
                        "A vehicle with this Plate Number is already registered.");
                }

                // Check duplicate Model
                if (!string.IsNullOrWhiteSpace(externalVehicleReg.Model) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.Model.ToLower() == externalVehicleReg.Model.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "Model",
                        "A vehicle with this Model is already registered.");
                }

                // Check duplicate Chassis Number
                if (!string.IsNullOrWhiteSpace(externalVehicleReg.ChasisNumber) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.ChasisNumber.ToLower() == externalVehicleReg.ChasisNumber.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "ChasisNumber",
                        "A vehicle with this Chassis Number is already registered.");
                }

                // Save only if there are no duplicate errors
                if (ModelState.IsValid)
                {
                externalVehicleReg.ApprovalStatus = "Draft";
                externalVehicleReg.IsReturned = false;

                    db.ExternalCustomerVehicleRegistration.Add(externalVehicleReg);
                    db.SaveChanges();
                }

            return Json(new[] { externalVehicleReg }.ToDataSourceResult(
                request, ModelState));
        }


        // UPDATE
        [HttpPost]
        public ActionResult Update( [DataSourceRequest] DataSourceRequest request, ExternalCustomerVehicleRegistration model)
        {
            var entity = db.ExternalCustomerVehicleRegistration
                .Find(model.ExternalCustomerVehicleRegistrationId);

            if (entity == null)
            {
                ModelState.AddModelError("",
                    "Vehicle registration was not found.");
            }
            else if (entity.ApprovalStatus == "Submitted" ||
                     entity.ApprovalStatus == "Approved")
            {
                ModelState.AddModelError("",
                    "A submitted or approved registration cannot be edited.");
            }
           // Check Plate Number only when changed
                if (!string.IsNullOrWhiteSpace(model.PlateNumber) &&
                    !string.Equals(
                        entity.PlateNumber?.Trim(),
                        model.PlateNumber.Trim(),
                        StringComparison.OrdinalIgnoreCase) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.ExternalCustomerVehicleRegistrationId !=
                            entity.ExternalCustomerVehicleRegistrationId &&
                        x.PlateNumber != null &&
                        x.PlateNumber.Trim().ToLower() ==
                            model.PlateNumber.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "PlateNumber",
                        "A vehicle with this Plate Number is already registered.");
                }

                // Check Model only when changed
                if (!string.IsNullOrWhiteSpace(model.Model) &&
                    !string.Equals(
                        entity.Model?.Trim(),
                        model.Model.Trim(),
                        StringComparison.OrdinalIgnoreCase) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.ExternalCustomerVehicleRegistrationId !=
                            entity.ExternalCustomerVehicleRegistrationId &&
                        x.Model != null &&
                        x.Model.Trim().ToLower() ==
                            model.Model.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "Model",
                        "A vehicle with this Model is already registered.");
                }

                // Check Chassis Number only when changed
                if (!string.IsNullOrWhiteSpace(model.ChasisNumber) &&
                    !string.Equals(
                        entity.ChasisNumber?.Trim(),
                        model.ChasisNumber.Trim(),
                        StringComparison.OrdinalIgnoreCase) &&
                    db.ExternalCustomerVehicleRegistration.Any(x =>
                        x.ExternalCustomerVehicleRegistrationId !=
                            entity.ExternalCustomerVehicleRegistrationId &&
                        x.ChasisNumber != null &&
                        x.ChasisNumber.Trim().ToLower() ==
                            model.ChasisNumber.Trim().ToLower()))
                {
                    ModelState.AddModelError(
                        "ChasisNumber",
                        "A vehicle with this Chassis Number is already registered.");
                }

                if (ModelState.IsValid)
                {
                    entity.EquipmentIdentityID = model.EquipmentIdentityID;
                    entity.EquipmentTypeID = model.EquipmentTypeID;
                    entity.EquipmentNameID = model.EquipmentNameID;
                    entity.EquipmentName = model.EquipmentName;
                    entity.Condition = model.Condition;
                    entity.EngineModel = model.EngineModel;
                    entity.OperatorName = model.OperatorName;
                    entity.EngineManufacturer = model.EngineManufacturer;
                    entity.Model = model.Model;
                    entity.Color = model.Color;
                    entity.TyreSize = model.TyreSize;
                    entity.PlateNumber = model.PlateNumber;
                    entity.EngineNumber = model.EngineNumber;
                    entity.IFRSCondition = model.IFRSCondition;
                    entity.ChasisNumber = model.ChasisNumber;
                    entity.CurentOdoMeter = model.CurentOdoMeter;
                    entity.LastMaintenanceOdometer =
                        model.LastMaintenanceOdometer;
                    entity.SerialNo = model.SerialNo;

                    db.SaveChanges();
            }

            return Json(new[] { model }.ToDataSourceResult(
                request, ModelState));
        }


        // DELETE
        [HttpPost]
        public ActionResult Delete(
            [DataSourceRequest] DataSourceRequest request,
            ExternalCustomerVehicleRegistration model)
        {
            var entity = db.ExternalCustomerVehicleRegistration
                      .Find(model.ExternalCustomerVehicleRegistrationId);

            if (entity == null)
            {
                ModelState.AddModelError("",
                    "Vehicle registration was not found.");
            }
            else if (entity.ApprovalStatus == "Submitted" ||
                     entity.ApprovalStatus == "Approved")
            {
                ModelState.AddModelError("",
                    "Submitted or approved registrations cannot be deleted.");
            }
            
        if (ModelState.IsValid)
            {
               
                
                    db.ExternalCustomerVehicleRegistration.Remove(entity);
                    db.SaveChanges();
                
            }

            return Json(new[] { model }.ToDataSourceResult(
                request, ModelState));
        }

        // SEND FOR APPROVAL
        [HttpPost]
        public ActionResult SendForApproval(int id)
        {
            var entity = db.ExternalCustomerVehicleRegistration
                .Find(id);

            if (entity == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Vehicle registration was not found."
                });
            }

            if (entity.IsSendForApproval ||
                entity.ApprovalStatus == "Approved")
            {
                return Json(new
                {
                    success = false,
                    message = "This registration has already been submitted or approved."
                });
            }

            // Required business validation before submission.
            if (entity.EquipmentIdentityID == Guid.Empty)
            {
                return Json(new
                {
                    success = false,
                    message = "Equipment Identity is required."
                });
            }

            if (entity.EquipmentTypeID == Guid.Empty)
            {
                return Json(new
                {
                    success = false,
                    message = "Equipment Type is required."
                });
            }

            if (entity.EquipmentNameID == Guid.Empty)
            {
                return Json(new
                {
                    success = false,
                    message = "Equipment Name is required."
                });
            }


            if (string.IsNullOrWhiteSpace(entity.Condition))
            {
                return Json(new
                {
                    success = false,
                    message = "Vehicle Condition is required."
                });
            }

            if (string.IsNullOrWhiteSpace(entity.OperatorName))
            {
                return Json(new
                {
                    success = false,
                    message = "Operator Name is required."
                });
            }

         

            entity.ApprovalStatus = "Submitted";
            entity.IsSendForApproval = true;
            entity.SendForApprovalBy = User.Identity.Name;
            entity.SendForApprovalTime = DateTime.Now;
            db.SaveChanges();

            return Json(new
            {
                success = true,
                message = "Vehicle registration sent for approval successfully."
            });
        }
        public ActionResult ExVehicle_Read([DataSourceRequest]DataSourceRequest request, int id)
        {
            IQueryable<ExternalCustomerVehicleValidation> vapproval = db.ExternalCustomerVehicleValidation.Where(x => x.parentId == id);
            var dsResult = vapproval.ToDataSourceResult(request, model => new 
            {
                CreatedBy = model.CreatedBy,
                DateCreated = model.DateCreated,
                LastModified = model.LastModified,
                ModifiedBy = model.ModifiedBy,
                Remark = model.Remark,
                Status = model.Status,
                parentId = model.parentId,
                ExternalCustomerVehicleValidationId = model.ExternalCustomerVehicleValidationId
            });
            return Json(dsResult);

        }




       
       
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ExVehicle_Approve([DataSourceRequest]DataSourceRequest request, ExternalCustomerVehicleValidation ExVehicleApproval, int id)
        {
            try
            {
               
                if (ExVehicleApproval.Status == MaintenanceConst.Approved)
                {
                    var entity = db.ExternalCustomerVehicleRegistration.Where(x => x.ExternalCustomerVehicleRegistrationId == id).FirstOrDefault();
                    entity.IsOnlineApproved = true;
                    entity.OnlineApprovedBy = User.Identity.Name;
                    entity.OnlineApprovedTime = DateTime.Now;
                    entity.Status = MaintenanceConst.Approved;
                    db.Entry(entity).State = EntityState.Modified;
                    db.SaveChanges();
                    
                }
                if (ExVehicleApproval.Status == MaintenanceConst.Rejected)
                {
                    var entity = db.ExternalCustomerVehicleRegistration.Where(x => x.ExternalCustomerVehicleRegistrationId == id).FirstOrDefault();
                    entity.IsSendForApproval = false;
                    db.Entry(entity).State = EntityState.Modified;
                    db.SaveChanges();
                }
                var appStatus = ExVehicleApproval.Status == MaintenanceConst.Approved ? "Approved" : "Rejected";
                var approval = new ExternalCustomerVehicleValidation()
                {
                    Status = appStatus,
                    parentId = id,
                    Remark = ExVehicleApproval.Remark,
                    DateCreated = DateTime.Now,
                    CreatedBy = User.Identity.Name,
                };
                db.ExternalCustomerVehicleValidation.Add(approval);
                db.SaveChanges();
            }
            catch (Exception e)
            {
            }
            return Json(new[] { ExVehicleApproval }.ToDataSourceResult(request));
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
