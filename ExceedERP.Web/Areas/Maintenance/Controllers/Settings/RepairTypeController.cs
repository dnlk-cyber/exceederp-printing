using ExceedERP.ApplicationServices.FleetManagement.FleetMaintenance;
using Kendo.Mvc.UI;
using System;
using ExceedERP.Web.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Kendo.Mvc.Extensions;
using ExceedERP.Helpers.Common;
using ExceedERP.Core.Domain.FleetManagement;
using ExceedERP.Core.Domain.Maintenance;
using ExceedERP.DataAccess.Context;
using System.Data.Entity;

namespace ExceedERP.Web.Areas.Maintenance.Controllers
{
    //[AuthorizeRoles(MaintenanceRoles.MaintenanceAdmin)]  
    public class RepairTypeController : Controller
    {
        IRepairTypeService _RepairTypeService;
        ExceedDbContext db = new ExceedDbContext();
        private ExceedDbContext _db = new ExceedDbContext();

        public RepairTypeController()
        {
            _RepairTypeService = new RepairTypeService();
        }
        
        public ActionResult Index()
        {
            ViewData["Categories"] = _db.ItemCategorys.Select(s => new
            {
                Code = s.ItemCategoryCode,
                Name = s.Name
            }).ToList();
            return View();
        }

        public JsonResult RepairType_Read([DataSourceRequest] DataSourceRequest request)
        {
            try
            {
                var data = db.RepairType
                    .Select(o => new
                    {
                        o.RepairTypeID,
                        o.Name,
                        o.Weight,
                        o.Code,
                        o.CategoryCode,
                        o.ServiceGroup,
                        o.SubCategoryCode,
                        o.StandaredTime,
                        o.AutomotiveStandaredHour,
                        o.PayableTime,
                        o.Difference,
                        o.LabourRateAtCompany,
                        o.LabourRateAtCustomer,
                        o.TotalAmountCompany,
                        o.TotalAmountCustomer,
                        o.Remark,
                        o.Place,
                        o.Reason,
                        o.Time,
                        o.Process,
                        o.IsGeneric
                    });

                return Json(data.ToDataSourceResult(request), JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                // Log exception (recommended)
                return Json(new { success = false, message = ex.Message });
            }
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public JsonResult RepairType_Create([DataSourceRequest] DataSourceRequest request, RepairType RepairType)
        {
            ModelState.Remove("RepairTypeID");
            List<RepairType> RepairTypes = _RepairTypeService.GetAll().Where(f => f.Name == RepairType.Name).ToList();
            //if (RepairTypes.Any())
            //{
            //    ModelState.Clear();
            //    ModelState.AddModelError("ExistingName", " Repair Type with Name Already Exists ");
            //}
            List<RepairType> RepairTypeCodes = _RepairTypeService.GetAll().Where(f => f.Code == RepairType.Code).ToList();
            if (RepairTypeCodes.Any())
            {
                ModelState.Clear();
                ModelState.AddModelError("ExistingName", " Repair Type with Code Already Exists ");
            }
            else
            {
                RepairType.RepairTypeID = Guid.NewGuid();

                if (RepairType != null)
                {
                    _RepairTypeService.Insert(RepairType);
                }
            }
            return this.Json(new[] { RepairType }.ToDataSourceResult(request, ModelState));
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public JsonResult RepairType_Update([DataSourceRequest] DataSourceRequest request, RepairType RepairType)
        {
            ModelState.Remove("RepairTypeID");

            if (RepairType == null)
            {
                return this.Json(new[] { RepairType }.ToDataSourceResult(request, ModelState));
            }

            var selectedSubcategory = _db.ItemCategorys
                .FirstOrDefault(x => x.ItemCategoryCode == RepairType.SubCategoryCode);
            var parentCode = selectedSubcategory?.ParentName ?? RepairType.CategoryCode;
            var siblingSubcategoryCodes = _db.ItemCategorys
                .Where(x => x.ParentName == parentCode)
                .Select(x => x.ItemCategoryCode)
                .ToList();

            if (!siblingSubcategoryCodes.Contains(RepairType.SubCategoryCode))
            {
                siblingSubcategoryCodes.Add(RepairType.SubCategoryCode);
            }

            List<RepairType> RepairTypes = _RepairTypeService.GetAll()
                .Where(f => f.Name == RepairType.Name
                    && f.RepairTypeID != RepairType.RepairTypeID
                    && !siblingSubcategoryCodes.Contains(f.SubCategoryCode))
                .ToList();
            if (RepairTypes.Any())
            {
                ModelState.Clear();
                ModelState.AddModelError("ExistingName", " Repair Type with Name Already Exists ");
            }
            List<RepairType> RepairTypeCodes = _RepairTypeService.GetAll()
                .Where(f => f.Code == RepairType.Code
                    && f.RepairTypeID != RepairType.RepairTypeID
                    && !siblingSubcategoryCodes.Contains(f.SubCategoryCode))
                .ToList();
            if (RepairTypeCodes.Any())
            {
                ModelState.Clear();
                ModelState.AddModelError("ExistingName", " Repair Type with Code Already Exists ");
            }

            if (ModelState.IsValid)
            {
                var existingRepairType = _db.RepairType.Find(RepairType.RepairTypeID);
                if (existingRepairType == null)
                {
                    ModelState.AddModelError("RepairTypeID", "The repair type was not found.");
                    return this.Json(new[] { RepairType }.ToDataSourceResult(request, ModelState));
                }

                RepairType.ModifiedBy = User.Identity.Name;
                RepairType.LastModified = DateTime.Now;

                var oldCode = existingRepairType.Code;
                var siblingRepairTypes = _db.RepairType
                    .Where(x => x.Code == oldCode && siblingSubcategoryCodes.Contains(x.SubCategoryCode))
                    .ToList();

                // The edited row must always be included, even when its code was
                // changed in the popup or no sibling row existed yet.
                if (!siblingRepairTypes.Any(x => x.RepairTypeID == existingRepairType.RepairTypeID))
                {
                    siblingRepairTypes.Add(existingRepairType);
                }

                using (var transaction = _db.Database.BeginTransaction())
                {
                    foreach (var siblingRepairType in siblingRepairTypes)
                    {
                        CopyRepairTypeValues(RepairType, siblingRepairType,
                            siblingRepairType.RepairTypeID == existingRepairType.RepairTypeID
                                ? RepairType.SubCategoryCode
                                : siblingRepairType.SubCategoryCode == null
                                ? RepairType.SubCategoryCode
                                : siblingRepairType.SubCategoryCode);
                    }

                    // If a sibling does not yet have this repair type, create it so
                    // the edited settings are available for every subcategory.
                    var existingSubcategoryCodes = new HashSet<string>(
                        siblingRepairTypes.Select(x => x.SubCategoryCode));
                    foreach (var siblingCode in siblingSubcategoryCodes
                        .Where(x => !existingSubcategoryCodes.Contains(x)))
                    {
                        var siblingCopy = new RepairType
                        {
                            RepairTypeID = Guid.NewGuid(),
                            DateCreated = DateTime.Now,
                            CreatedBy = User.Identity.Name
                        };
                        CopyRepairTypeValues(RepairType, siblingCopy, siblingCode);
                        _db.RepairType.Add(siblingCopy);
                    }

                    _db.SaveChanges();
                    transaction.Commit();
                }
            }


            return this.Json(new[] { RepairType }.ToDataSourceResult(request, ModelState));
        }

        private static void CopyRepairTypeValues(RepairType source, RepairType target, string subcategoryCode)
        {
            target.CategoryCode = source.CategoryCode;
            target.SubCategoryCode = subcategoryCode;
            target.ServiceGroup = source.ServiceGroup;
            target.Code = source.Code;
            target.Name = source.Name;
            target.IsGeneric = source.IsGeneric;
            target.Weight = source.Weight;
            target.StandaredTime = source.StandaredTime;
            target.AutomotiveStandaredHour = source.AutomotiveStandaredHour;
            target.PayableTime = source.PayableTime;
            target.Difference = source.Difference;
            target.LabourRateAtCompany = source.LabourRateAtCompany;
            target.LabourRateAtCustomer = source.LabourRateAtCustomer;
            target.TotalAmountCompany = source.TotalAmountCompany;
            target.TotalAmountCustomer = source.TotalAmountCustomer;
            target.Remark = source.Remark;
            target.Reason = source.Reason;
            target.Place = source.Place;
            target.Time = source.Time;
            target.Process = source.Process;
            target.ModifiedBy = source.ModifiedBy;
            target.LastModified = source.LastModified;
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public JsonResult RepairType_Destroy([DataSourceRequest] DataSourceRequest request, RepairType RepairType)
        {
            var RepairTypes = _RepairTypeService.GetById(RepairType.RepairTypeID);
            if (RepairTypes != null)
            {
                _RepairTypeService.Delete(RepairTypes);
                UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name, "Deleted Repair Type number " + RepairType.RepairTypeID);

            }

            return this.Json(new[] { RepairType }.ToDataSourceResult(request));
        }
        
        public ActionResult RepairTypeDDBind()
        {

            var fleets = _RepairTypeService.GetAll().Select(s => new
            {
                Name = s.Code + " - " + s.Name,
                Value = s.RepairTypeID
            });

            return Json(fleets, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
