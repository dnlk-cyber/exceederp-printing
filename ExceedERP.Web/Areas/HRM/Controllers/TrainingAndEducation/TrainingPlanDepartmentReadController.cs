using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ExceedERP.Core.Domain.Common;
using ExceedERP.DataAccess.Context;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Web.Controllers;
using ExceedERP.Web.Helpers;
using System;
using ExceedERP.Core.Domain.Common.HRM;
using ExceedERP.Core.Domain.Finance.GL;
using ExceedERP.Core.Domain.HRM.HRMPlan;
using ExceedERP.Helpers.Common;
namespace ExceedERP.Web.Areas.HRM.Controllers.TrainingAndEducation
{
    public class TrainingPlanDepartmentReadController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        public ActionResult Index()
        {
            GetProvider();
            GetCourse();
            GetTargetGroup();
            GetPeriod();
            PopulateViewData();
            TraininigPlans();
            return View();
        }
        private void PopulateViewData()
        {
            ViewData["organization"] = db.MainCompanyStructures.AsNoTracking()
                .Select(x => new { x.OrgStructureId, x.Name }).ToList();
        }

        public JsonResult GetStructures()
        {
            var structures = db.MainCompanyStructures.AsNoTracking()
                .Select(x => new { x.OrgStructureId, x.Name }).ToList();
            return Json(structures, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetCourse()
        {
            var courses = db.Lookups.AsNoTracking()
                .Where(x => x.LookupType == LookUpTypes.COURSE && x.IsActive)
                .Select(x => new { x.LookupId, x.Description }).ToList();
            ViewData["CourseList"] = courses;
            return Json(courses, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetTargetGroup()
        {
            var groups = db.Lookups.AsNoTracking()
                .Where(x => x.LookupType == LookUpTypes.TARGET_GROUP && x.IsActive)
                .Select(x => new { x.LookupId, x.Description }).ToList();
            ViewData["TargetGroupList"] = groups;
            return Json(groups, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetProvider()
        {
            var providers = db.Companies.AsNoTracking()
                .Where(x => x.Category == "1" && x.IsActive)
                .Select(x => new { x.MainCompanyId, x.TradeName }).ToList();
            ViewData["Companies"] = providers;
            return Json(providers, JsonRequestBehavior.AllowGet);
        }

        private void TraininigPlans()
        {
            // Summary details are linked by AssesmentSummaryId, including older records
            // whose optional Summary navigation property was never populated.
            var approvedSummaries =
                from detail in db.NeedAssessmentSummaryDetails
                join summary in db.NeedAssessmentSummary
                    on detail.AssesmentSummaryId equals summary.NeedAssessmentSummaryId
                where summary.IsApproved
                select new { detail.AssesmentId, summary.NeedAssessmentSummaryId, summary.CostPerPerson };

            var assessments = db.NeedAssessments
                .Where(x => x.IsSummarized
                    && (x.IsThirdSendForApproval
                        || approvedSummaries.Any(summary => summary.AssesmentId == x.AssesmentId)))
                .ToList();
            if (!assessments.Any()) return;

            foreach (var need in assessments)
            {
                var trainigRequest = db.TrainingNeedRequests.Where(x => x.AssesmentId == need.AssesmentId);
                var existingPlan = db.TrainingPlans
                                .FirstOrDefault(x => x.LookupId == need.LookupId &&
                                x.GlFiscalYearId==need.GlFiscalYearId);
                var noOfPeople = trainigRequest.Select(x => x.EmployeeId).Distinct().Count();
                var costPerPerson = approvedSummaries
                    .Where(x => x.AssesmentId == need.AssesmentId)
                    .OrderByDescending(x => x.NeedAssessmentSummaryId)
                    .Select(x => (double?)x.CostPerPerson)
                    .FirstOrDefault() ?? existingPlan?.CostPerPerson ?? 0;
                if (existingPlan == null)
                {
                    var entity = new TrainingPlan
                    {
                        GlFiscalYearId = need.GlFiscalYearId,
                        NoofTrainee = noOfPeople,
                        CostPerPerson = costPerPerson,
                        Course = need.LookupId,
                        LookupId = need.LookupId,
                        BusinessUnitId = need.BusinessUnitId,
                        WorkUnit = need.OrgStructureId ?? 0,
                        MainCompanyId = need.MainCompanyId,
                        TotalCost = (double)costPerPerson * noOfPeople,
                        Remark = need.Remark,
                        DateCreated = DateTime.Now,
                        LastModified = need.LastModified,
                        CreatedBy = User.Identity.Name,
                        ModifiedBy = need.ModifiedBy,
                        OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                    };

                    db.TrainingPlans.Add(entity);
                }
                else
                {
                    if (existingPlan.Course == 0) existingPlan.Course = need.LookupId;
                    existingPlan.NoofTrainee = noOfPeople;
                    existingPlan.CostPerPerson = costPerPerson;
                    existingPlan.TotalCost = (double) costPerPerson * noOfPeople;
                    existingPlan.LastModified = DateTime.Now;
                    existingPlan.ModifiedBy = User.Identity.Name;
                    db.Entry(existingPlan).State = EntityState.Modified;
                }

                db.SaveChanges();
            }
        }

        private JsonResult GetPeriod()
        {
            var periods = db.GLFiscalYears.AsNoTracking()
                .Select(x => new { x.GlFiscalYearId, x.Name }).ToList();
            ViewData["PeriodList"] = periods;
            return Json(periods, JsonRequestBehavior.AllowGet);
        }

        public ActionResult TrainingPlanDepartment_Read([DataSourceRequest]DataSourceRequest request)
        {

            List<int> mybraches = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);
            var empId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            IQueryable<TrainingPlan> trainingplans = db.TrainingPlans/*.Where(x => mybraches.Contains(x.b))*/;// && orgId.Contains(x.WorkUnit));
            DataSourceResult result = trainingplans.ToDataSourceResult(request, trainingPlan => new
            {
                TrainingPlanId = trainingPlan.TrainingPlanId,
                GlFiscalYearId = trainingPlan.GlFiscalYearId,
                Course = trainingPlan.Course,
                WorkUnit = trainingPlan.WorkUnit,
                NoofTrainee = trainingPlan.NoofTrainee,
                LookupId = trainingPlan.LookupId,
                MainCompanyId = trainingPlan.MainCompanyId,
                CostPerPerson = trainingPlan.CostPerPerson,
                TotalCost = trainingPlan.TotalCost,
                Remark = trainingPlan.Remark,
                DateCreated = trainingPlan.DateCreated,
                LastModified = trainingPlan.LastModified,
                CreatedBy = trainingPlan.CreatedBy,
                ModifiedBy = trainingPlan.ModifiedBy,
                OrgBranchName = trainingPlan.OrgBranchName,
            });

            return Json(result);
        }

        public ActionResult TrainingPlanDepartmentRead_Read([DataSourceRequest]DataSourceRequest request)
        {

            List<int> mybraches = UserInformationHelper.GetUserBranchsAsInt(User.Identity.Name);
            var empId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            IQueryable<TrainingPlan> trainingplans = db.TrainingPlans/*.Where(x => mybraches.Contains(x.OrgBranchName))*/;// && orgId.Contains(x.WorkUnit));
            DataSourceResult result = trainingplans.ToDataSourceResult(request, trainingPlan => new
            {
                TrainingPlanId = trainingPlan.TrainingPlanId,
                GlFiscalYearId = trainingPlan.GlFiscalYearId,
                Course = trainingPlan.Course,
                WorkUnit = trainingPlan.WorkUnit,
                NoofTrainee = trainingPlan.NoofTrainee,
                LookupId = trainingPlan.LookupId,
                MainCompanyId = trainingPlan.MainCompanyId,
                CostPerPerson = trainingPlan.CostPerPerson,
                TotalCost = trainingPlan.TotalCost,
                Remark = trainingPlan.Remark,
                DateCreated = trainingPlan.DateCreated,
                LastModified = trainingPlan.LastModified,
                CreatedBy = trainingPlan.CreatedBy,
                ModifiedBy = trainingPlan.ModifiedBy,
                OrgBranchName = trainingPlan.OrgBranchName,
            });

            return Json(result);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TrainingPlanDepartmentRead_Create([DataSourceRequest]DataSourceRequest request, TrainingPlan trainingPlan)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {

                var entity = new TrainingPlan
                {

                    GlFiscalYearId = trainingPlan.GlFiscalYearId,
                    Course = trainingPlan.Course,
                    NoofTrainee = trainingPlan.NoofTrainee,
                    LookupId = trainingPlan.LookupId,
                    MainCompanyId = trainingPlan.MainCompanyId,
                    WorkUnit = trainingPlan.WorkUnit,
                    CostPerPerson = trainingPlan.CostPerPerson,
                    TotalCost = trainingPlan.TotalCost,
                    Remark = trainingPlan.Remark,
                    DateCreated = DateTime.Now,
                    LastModified = trainingPlan.LastModified,
                    CreatedBy = User.Identity.Name,
                    ModifiedBy = trainingPlan.ModifiedBy,
                    OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                };

                db.TrainingPlans.Add(entity);
                db.SaveChanges();
                trainingPlan.TrainingPlanId = entity.TrainingPlanId;
            }

            return Json(new[] { trainingPlan }.ToDataSourceResult(request, ModelState));
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TrainingPlanDepartmentRead_Update([DataSourceRequest]DataSourceRequest request, TrainingPlan trainingPlan)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {
                double totalCost = trainingPlan.NoofTrainee * trainingPlan.CostPerPerson;
                var entity = new TrainingPlan
                {

                    TrainingPlanId = trainingPlan.TrainingPlanId,
                    GlFiscalYearId = trainingPlan.GlFiscalYearId,
                    WorkUnit = trainingPlan.WorkUnit,
                    Course = trainingPlan.Course,
                    NoofTrainee = trainingPlan.NoofTrainee,
                    LookupId = trainingPlan.LookupId,
                    MainCompanyId = trainingPlan.MainCompanyId,
                    CostPerPerson = trainingPlan.CostPerPerson,
                    TotalCost = totalCost,//trainingPlan.TotalCost,
                    Remark = trainingPlan.Remark,
                    DateCreated = trainingPlan.DateCreated,
                    LastModified = DateTime.Now,
                    CreatedBy = trainingPlan.CreatedBy,
                    ModifiedBy = User.Identity.Name,
                    OrgBranchName = trainingPlan.OrgBranchName,

                };

                db.TrainingPlans.Attach(entity);
                db.Entry(entity).State = EntityState.Modified;
                db.SaveChanges();
            }

            return Json(new[] { trainingPlan }.ToDataSourceResult(request, ModelState));
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TrainingPlanDepartmentRead_Destroy([DataSourceRequest]DataSourceRequest request, TrainingPlan trainingPlan)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {
                var entity = new TrainingPlan
                {
                    TrainingPlanId = trainingPlan.TrainingPlanId,

                    GlFiscalYearId = trainingPlan.GlFiscalYearId,
                    Course = trainingPlan.Course,
                    WorkUnit = trainingPlan.WorkUnit,
                    NoofTrainee = trainingPlan.NoofTrainee,
                    LookupId = trainingPlan.LookupId,
                    MainCompanyId = trainingPlan.MainCompanyId,
                    CostPerPerson = trainingPlan.CostPerPerson,
                    TotalCost = trainingPlan.TotalCost,
                    Remark = trainingPlan.Remark,
                    DateCreated = trainingPlan.DateCreated,
                    LastModified = trainingPlan.LastModified,
                    CreatedBy = trainingPlan.CreatedBy,
                    ModifiedBy = trainingPlan.ModifiedBy,
                    OrgBranchName = trainingPlan.OrgBranchName,

                };
                #region delete log
                UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name, "Deleted training plan information of fiscal year" + trainingPlan.GlFiscalYear.Name + " and training provider " + trainingPlan.Course);
                #endregion
                db.TrainingPlans.Attach(entity);
                db.TrainingPlans.Remove(entity);
                db.SaveChanges();
            }

            return Json(new[] { trainingPlan }.ToDataSourceResult(request, ModelState));
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
