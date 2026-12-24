using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ExceedERP.Core.Domain.Common;
using ExceedERP.Core.Domain.HRM;
using ExceedERP.DataAccess.Context;
using ExceedERP.Web.Areas.HRM.Controllers.Profile;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Web.Controllers;
using System;
using ExceedERP.Core.Domain;
using ExceedERP.Core.Domain.Common.HRM;
using ExceedERP.Web.Helpers;
using ExceedERP.Core.Domain.Finance.GL;
using ExceedERP.Core.Domain.HRM.TrainingEducation;
using ExceedERP.Helpers.Common;
using ExceedERP.Core.Domain.Global;
using ExceedERP.Helpers.HR;
using ExceedERP.Web.Hubs;

namespace ExceedERP.Web.Areas.HRM.Controllers.TrainingAndEducation
{

    [AuthorizeRoles(HrmConstants.HRTrainingUser)]
    public class CourseTrackingController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        private readonly CacheData CacheData = new CacheData();

    
        public ActionResult Index()
        {
            PopulateViewData();
          

            return View();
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
              PersonId = i.Id,
          }).AsQueryable();
            ViewData["Branches"] = CacheData.GetBranchCaches().Select(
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
            ViewData["Departments"] = CacheData.GetWorkUnitCaches().Select(
               i => new
               {
                   Name = i.Name,
                   OrgStructureId = i.Id,
               }).AsQueryable();
            ViewData["CourseList"] = db.Lookups.Where(l => l.LookupType == LookUpTypes.COURSE && l.IsActive).AsQueryable();
            //var branch = db.Branch.ToList();
            //ViewData["Branches"] = branch;
            var plans = db.TrainingPlans.ToList();
            ViewData["plan"] = plans;
            ViewData["ProviderList"] = db.Companies.AsQueryable();
            var lookups = db.Lookups.Where(l => l.LookupType == LookUpTypes.EDUCATION_LEVEL);
            ViewData["EducationLevel"] = lookups;
            ViewData["Criterias"] = db.TrainingEvaluationCriterias.Where(x => !x.TrainingCourseId.HasValue).ToList();
            ViewData["TraTypeList"] = db.Lookups.Where(l => l.LookupType == LookUpTypes.COURSE && l.IsActive).AsQueryable();
            ViewData["isEthiopicDate"] = HrHelper.GetDatePreference();

        }

        public void SetDate(string name, string value)
        {
            if (name == "FromAmharic")
            {
         
                var From = HrHelper.ParseEthiopicDate(value);
            }
            else if (name == "ToAmharic")
            {
                var To = HrHelper.ParseEthiopicDate(value);
            }
        }
        public JsonResult GetCourse()
        {
            var courseList = db.Lookups.AsQueryable();
            if (courseList.Count() > 0)
            {
                courseList = courseList.Where(l => l.LookupType == LookUpTypes.COURSE && l.IsActive).AsQueryable();
            }
            ViewData["CourseList"] = courseList != null ? courseList.ToList() : new List<Lookup>();
            return Json(courseList.Select(p => new { LookupId = p.LookupId, Description = p.Description }), JsonRequestBehavior.AllowGet);
        }
        public JsonResult GetEmployee()
        {
            HRMInputs inputs = new HRMInputs();

            var list = inputs.GetEmployees(User.Identity.Name);
            ViewData["EmployeeList"] = list.Where(x => x.IsActive);
            var levels = TraineeController.GetTraineeEducationLevels(db, list.Select(x => x.PersonId));
            return Json(list.Select(p => new
            {
                p.PersonId,
                p.FullName,
                EducationLevel = levels.TryGetValue(p.PersonId, out var level) ? (int?)level : null
            }), JsonRequestBehavior.AllowGet);
        }
        public JsonResult GetProvider()
        {
            var providerlist = db.Companies.AsQueryable();
            if (providerlist.Count() > 0)
            {
                providerlist = providerlist.Where(c => c.Category == "1" && c.IsActive).AsQueryable();
            }
            ViewData["ProviderList"] = providerlist != null ? providerlist.ToList() : new List<MainCompany>();
            return Json(providerlist.Select(p => new { MainCompanyId = p.MainCompanyId, TradeName = p.TradeName }), JsonRequestBehavior.AllowGet);
        }
        public JsonResult GetPeriod()
        {
            var periodList = db.GLFiscalYears;

            ViewData["PeriodList"] = periodList != null ? periodList.ToList() : new List<GlFiscalYear>();
            return Json(periodList.Select(p => new { GlFiscalYearId = p.GlFiscalYearId, Name = p.Name }), JsonRequestBehavior.AllowGet);
        }
        public JsonResult TrainingType()
        {
            var traTypeList = db.Lookups.AsQueryable().ToList();
            if (traTypeList.Any())
            {
                traTypeList = traTypeList.Where(l => l.LookupType == LookUpTypes.TRAINING_TYPE).OrderBy(o => o.LookupType).ToList();

            }
            ViewData["TraTypeList"] = traTypeList.Count > 0 ? traTypeList.ToList() : new List<Lookup>();
            return Json(traTypeList.Select(p => new { LookupId = p.LookupId, Description = p.Description }), JsonRequestBehavior.AllowGet);
        }

        [AuthorizeRoles(HrmConstants.HRTrainingUser, HrmConstants.HRAdmin)]
        public ActionResult CourseTrackings_Read([DataSourceRequest]DataSourceRequest request)
        {
            //List<string> mybraches = UserInformationHelper.GetUserBranchs(User.Identity.Name);
            IQueryable<CourseTracking> coursetrackings = db.CourseTrackings.AsQueryable();//.Where(x => mybraches.Contains(x.OrgBranchName));
            DataSourceResult result = coursetrackings.ToDataSourceResult(request, courseTracking => new
            {
                CourseTrackingId = courseTracking.CourseTrackingId,
                GlFiscalYearId = courseTracking.GlFiscalYearId,
                NoOfTrainee = courseTracking.NoOfTrainee,
                TrainingPlanId = courseTracking.TrainingPlanId,
                TrainingRequestType = courseTracking.TrainingRequestType,
                LookupId = courseTracking.LookupId,
                From = courseTracking.From,
                To = courseTracking.To,
                Cost = courseTracking.Cost,
                TrainingType = courseTracking.TrainingType,
                MainCompanyId = courseTracking.MainCompanyId,
                Remark = courseTracking.Remark,
                FromAmharic = courseTracking.FromAmharic,
                ToAmharic = courseTracking.ToAmharic,
                DateCreated = courseTracking.DateCreated,
                LastModified = courseTracking.LastModified,
                CreatedBy = courseTracking.CreatedBy,
                ModifiedBy = courseTracking.ModifiedBy,
                OrgBranchName = courseTracking.OrgBranchName,
                TrainingLocation = courseTracking.TrainingLocation,
                TrainingTerm = courseTracking.TrainingTerm,
                IsOnJob = courseTracking.IsOnJob,
            });

            return Json(result);
        }

        private sealed class ApprovedPlanDetails
        {
            public int GlFiscalYearId { get; set; }
            public int LookupId { get; set; }
            public int? MainCompanyId { get; set; }
            public int NoOfTrainee { get; set; }
            public decimal Cost { get; set; }
            public DateTime? From { get; set; }
            public DateTime? To { get; set; }
        }

        private ApprovedPlanDetails FindApprovedPlan(int id)
        {
            var summary = db.NeedAssessmentSummary.AsNoTracking()
                .FirstOrDefault(x => x.NeedAssessmentSummaryId == id && x.IsApproved && !x.IsRejected);
            if (summary == null)
                return null;

            var assessmentIds = db.NeedAssessmentSummaryDetails
                .Where(x => x.AssesmentSummaryId == id)
                .Select(x => x.AssesmentId);
            var dates = db.NeedAssessments.AsNoTracking()
                .Where(x => assessmentIds.Contains(x.AssesmentId)
                    && x.From.HasValue && x.To.HasValue && x.From <= x.To);

            return new ApprovedPlanDetails
            {
                GlFiscalYearId = summary.GlFiscalYearId,
                LookupId = summary.LookupId,
                MainCompanyId = summary.MainCompanyId,
                NoOfTrainee = summary.NoOfStaff,
                Cost = Convert.ToDecimal(summary.TotalCost),
                From = dates.Min(x => x.From),
                To = dates.Max(x => x.To)
            };
        }

        [HttpGet]
        public JsonResult GetApprovedPlanDefaults(int id)
        {
            var plan = FindApprovedPlan(id);
            if (plan == null)
                return Json(new { Success = false, Message = "Select an approved training plan summary." }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                Success = true,
                plan.GlFiscalYearId,
                plan.LookupId,
                plan.MainCompanyId,
                plan.NoOfTrainee,
                plan.Cost,
                From = plan.From?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                To = plan.To?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                FromAmharic = plan.From.HasValue ? HrHelper.GetECDate(plan.From.Value) : null,
                ToAmharic = plan.To.HasValue ? HrHelper.GetECDate(plan.To.Value) : null
            }, JsonRequestBehavior.AllowGet);
        }

        private bool ApplyPlanAndValidateDates(CourseTracking courseTracking)
        {
            if (courseTracking.TrainingPlanId.GetValueOrDefault() > 0)
            {
                var plan = FindApprovedPlan(courseTracking.TrainingPlanId.Value);
                if (plan == null)
                {
                    ModelState.AddModelError("TrainingPlanId", "Select an approved training plan summary.");
                    return false;
                }

                courseTracking.GlFiscalYearId = plan.GlFiscalYearId;
                courseTracking.LookupId = plan.LookupId;
                if (plan.MainCompanyId.HasValue)
                    courseTracking.MainCompanyId = plan.MainCompanyId.Value;
                courseTracking.NoOfTrainee = plan.NoOfTrainee;
                courseTracking.Cost = plan.Cost;
                courseTracking.TrainingRequestType = TrainingRequestType.With_Plan;

                if (plan.From.HasValue && plan.To.HasValue)
                {
                    courseTracking.From = plan.From.Value;
                    courseTracking.To = plan.To.Value;
                    courseTracking.FromAmharic = HrHelper.GetECDate(courseTracking.From);
                    courseTracking.ToAmharic = HrHelper.GetECDate(courseTracking.To);
                    return true;
                }
            }
            else
            {
                courseTracking.TrainingPlanId = null;
                courseTracking.TrainingRequestType = TrainingRequestType.Without_Plan;
            }

            // Older approved summaries without a scheduled date and unplanned courses
            // still require dates to be entered in the configured calendar.
            if (HrHelper.GetDatePreference())
            {
                if (string.IsNullOrWhiteSpace(courseTracking.FromAmharic) ||
                    string.IsNullOrWhiteSpace(courseTracking.ToAmharic))
                {
                    ModelState.AddModelError("", "Both From and To Date fields are mandatory.");
                    return false;
                }
                try
                {
                    courseTracking.From = HrHelper.ParseEthiopicDate(courseTracking.FromAmharic);
                    courseTracking.To = HrHelper.ParseEthiopicDate(courseTracking.ToAmharic);
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Select valid From and To dates.");
                    return false;
                }
            }
            else
            {
                if (courseTracking.From == default(DateTime) || courseTracking.To == default(DateTime))
                {
                    ModelState.AddModelError("", "Both From and To Date fields are mandatory.");
                    return false;
                }
                courseTracking.FromAmharic = HrHelper.GetECDate(courseTracking.From);
                courseTracking.ToAmharic = HrHelper.GetECDate(courseTracking.To);
            }

            if (courseTracking.From.Date > courseTracking.To.Date)
            {
                ModelState.AddModelError("", "Please check the date range.");
                return false;
            }

            return true;
        }

        internal static bool AddApprovedPlanTrainees(ExceedDbContext context, CourseTracking tracking, out string error)
        {
            error = null;
            if (!tracking.TrainingPlanId.HasValue)
                return true;

            var planId = tracking.TrainingPlanId.Value;
            var summary = context.NeedAssessmentSummary.AsNoTracking()
                .FirstOrDefault(x => x.NeedAssessmentSummaryId == planId && x.IsApproved && !x.IsRejected);
            if (summary == null)
                return true;

            var assessmentIds = context.NeedAssessmentSummaryDetails
                .Where(x => x.AssesmentSummaryId == planId)
                .Select(x => x.AssesmentId);

            var assignedEmployees =
                (from need in context.TrainingNeedRequests
                 join employee in context.Person_Employee on need.EmployeeId equals employee.EmployeeId
                 where assessmentIds.Contains(need.AssesmentId)
                 select employee.EmployeeId).Distinct().ToList();

            var registeredEmployees = context.Trainee
                .Where(x => x.CourseTrackingId == tracking.CourseTrackingId)
                .Select(x => x.EmployeeId).ToList();
            var missingEmployees = assignedEmployees.Except(registeredEmployees).ToList();

            if (missingEmployees.Count == 0)
                return true;

            if (registeredEmployees.Count + missingEmployees.Count > summary.NoOfStaff)
            {
                error = "The assigned employees exceed the approved number of trainees. Correct the training plan or the trainee list before importing.";
                return false;
            }

            var educationLevels = TraineeController.GetTraineeEducationLevels(context, missingEmployees);
            context.Trainee.AddRange(missingEmployees.Select(employeeId => new Trainee
            {
                CourseTrackingId = tracking.CourseTrackingId,
                EmployeeId = employeeId,
                EducationLevel = educationLevels.TryGetValue(employeeId, out var level) ? (int?)level : null,
                IsCompleteTraining = false
            }));
            return true;
        }

        [AuthorizeRoles(HrmConstants.HRTrainingUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult CourseTrackings_Create([DataSourceRequest]DataSourceRequest request, CourseTracking courseTracking)
        {
            ModelState.Clear();

            if (!ApplyPlanAndValidateDates(courseTracking))
                return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));

            if (courseTracking.TrainingType == Core.Domain.Common.TrainingType.EDUCATION)
            {
                courseTracking.TrainingTerm = TrainingTerm.LONG;
            }
            else
            {
                courseTracking.TrainingTerm = TrainingTerm.SHORT;
            }
            if (ModelState.IsValid)
            {
                var entity = new CourseTracking
                {
                    GlFiscalYearId = courseTracking.GlFiscalYearId,
                    TrainingPlanId = courseTracking.TrainingPlanId,
                    TrainingRequestType = courseTracking.TrainingRequestType,
                    NoOfTrainee = courseTracking.NoOfTrainee,
                    LookupId = courseTracking.LookupId,
                    From = courseTracking.From,
                    To = courseTracking.To,
                    Cost = courseTracking.Cost,
                    TrainingType = courseTracking.TrainingType,
                    MainCompanyId = courseTracking.MainCompanyId,
                    Remark = courseTracking.Remark,
                    FromAmharic = courseTracking.FromAmharic,
                    ToAmharic = courseTracking.ToAmharic,
                    DateCreated = DateTime.Now,
                    LastModified = courseTracking.LastModified,
                    CreatedBy = User.Identity.Name,
                    ModifiedBy = courseTracking.ModifiedBy,
                    OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                    TrainingLocation = courseTracking.TrainingLocation,
                    TrainingTerm = courseTracking.TrainingTerm,
                    IsOnJob = courseTracking.IsOnJob,
                };

                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    db.CourseTrackings.Add(entity);
                    db.SaveChanges();

                    if (!AddApprovedPlanTrainees(db, entity, out var error))
                    {
                        ModelState.AddModelError("", error);
                        return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }
                courseTracking.CourseTrackingId = entity.CourseTrackingId;

                #region operation log

                UserHelper.OperationLog(Request.UserHostAddress, "Course Tracking ", "Success", User.Identity.Name, User.Identity.Name + " add new Course Tracking adding date " + DateTime.Today.ToShortDateString(), Modules.HRM);

                #endregion

            }

            return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
        }

        [AuthorizeRoles(HrmConstants.HRTrainingUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult CourseTrackings_Update([DataSourceRequest]DataSourceRequest request, CourseTracking courseTracking)
        {
            ModelState.Clear();

            if (!ApplyPlanAndValidateDates(courseTracking))
                return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));

            if (ModelState.IsValid)
            {
                if (courseTracking.TrainingType == Core.Domain.Common.TrainingType.EDUCATION)
                {
                    courseTracking.TrainingTerm = TrainingTerm.LONG;
                }
                else
                {
                    courseTracking.TrainingTerm = TrainingTerm.SHORT;
                }
                var entity = new CourseTracking
                {
                    CourseTrackingId = courseTracking.CourseTrackingId,
                    GlFiscalYearId = courseTracking.GlFiscalYearId,
                    NoOfTrainee = courseTracking.NoOfTrainee,
                    TrainingPlanId = courseTracking.TrainingPlanId,
                    TrainingRequestType = courseTracking.TrainingRequestType,
                    LookupId = courseTracking.LookupId,
                    From = courseTracking.From,
                    To = courseTracking.To,
                    Cost = courseTracking.Cost,
                    TrainingType = courseTracking.TrainingType,
                    MainCompanyId = courseTracking.MainCompanyId,
                    Remark = courseTracking.Remark,
                    FromAmharic = courseTracking.FromAmharic,
                    DateCreated = courseTracking.DateCreated,
                    LastModified = DateTime.Now,
                    CreatedBy = courseTracking.CreatedBy,
                    ModifiedBy = User.Identity.Name,
                    OrgBranchName = courseTracking.OrgBranchName,
                    ToAmharic = courseTracking.ToAmharic,
                    TrainingLocation = courseTracking.TrainingLocation,
                    TrainingTerm = courseTracking.TrainingTerm,
                    IsOnJob = courseTracking.IsOnJob,

                };

                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    var stored = db.CourseTrackings.AsNoTracking()
                        .FirstOrDefault(x => x.CourseTrackingId == entity.CourseTrackingId);
                    if (stored == null)
                    {
                        ModelState.AddModelError("", "Course tracking record not found.");
                        return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
                    }

                    if (stored.TrainingPlanId != entity.TrainingPlanId &&
                        db.Trainee.Any(x => x.CourseTrackingId == entity.CourseTrackingId))
                    {
                        ModelState.AddModelError("TrainingPlanId", "This course already has trainees. Remove the trainee records before changing its training plan.");
                        return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
                    }

                    if (!AddApprovedPlanTrainees(db, entity, out var error))
                    {
                        ModelState.AddModelError("", error);
                        return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
                    }

                    db.CourseTrackings.Attach(entity);
                    db.Entry(entity).State = EntityState.Modified;
                    db.SaveChanges();
                    transaction.Commit();
                }

                #region operation log

                UserHelper.OperationLog(Request.UserHostAddress, "Course Tracking ", "Success", User.Identity.Name, User.Identity.Name + " update Course Tracking updated date " + DateTime.Today.ToShortDateString(), Modules.HRM);

                #endregion
            }


            return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
        }
        string ErrorMessage = "";
        private bool CheckCourseDetailForDelete(int id)
        {
            var trainee = db.Trainee.Where(x => x.CourseTrackingId == id).FirstOrDefault();
            if (trainee != null)
            {
                ErrorMessage = "You cannot delete course traking infomation. please delete Trainee information First!!";
                return false;
            }
            //var trainingoutc= db.trainin
            return true;
        }

        [AuthorizeRoles(HrmConstants.HRAdmin)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult CourseTrackings_Destroy([DataSourceRequest]DataSourceRequest request, CourseTracking courseTracking)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {
                if (!CheckCourseDetailForDelete(courseTracking.CourseTrackingId))
                { ModelState.AddModelError("", ErrorMessage); }
                else
                {
                    var entity = new CourseTracking
                    {
                        CourseTrackingId = courseTracking.CourseTrackingId,
                        GlFiscalYearId = courseTracking.GlFiscalYearId,
                        TrainingPlanId = courseTracking.TrainingPlanId,
                        NoOfTrainee = courseTracking.NoOfTrainee,
                        LookupId = courseTracking.LookupId,
                        From = courseTracking.From,
                        To = courseTracking.To,
                        Cost = courseTracking.Cost,
                        TrainingType = courseTracking.TrainingType,
                        MainCompanyId = courseTracking.MainCompanyId,
                        Remark = courseTracking.Remark,
                        DateCreated = courseTracking.DateCreated,
                        LastModified = courseTracking.LastModified,
                        CreatedBy = courseTracking.CreatedBy,
                        ModifiedBy = courseTracking.ModifiedBy,
                        OrgBranchName = courseTracking.OrgBranchName,
                        TrainingLocation = courseTracking.TrainingLocation,
                        TrainingTerm = courseTracking.TrainingTerm,
                        IsOnJob = courseTracking.IsOnJob,
                    };
                    #region delete log
                    UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name, "Deleted clearance information of training provider " + courseTracking.MainCompanyId);
                    #endregion
                    db.CourseTrackings.Attach(entity);
                    db.CourseTrackings.Remove(entity);
                    db.SaveChanges();
                }
            }

            return Json(new[] { courseTracking }.ToDataSourceResult(request, ModelState));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult SendCourseTrackingNotifications(int courseTrackingId)
        {
            var courseTracking = db.CourseTrackings
                .FirstOrDefault(x => x.CourseTrackingId == courseTrackingId);

            if (courseTracking == null)
            {
                return Json(new
                {
                    Success = false,
                    Message = "The selected course schedule was not found."
                });
            }

            if (courseTracking.To.Date < DateTime.Today)
            {
                return Json(new
                {
                    Success = false,
                    Message = "This course has already expired. Please update the schedule before sending notifications."
                });
            }

            var trainees = db.Trainee
                .Where(x => x.CourseTrackingId == courseTrackingId)
                .Select(x => x.EmployeeId)
                .Distinct()
                .ToList();

            if (!trainees.Any())
            {
                return Json(new
                {
                    Success = false,
                    Message = "No employees are assigned to this course. Please add trainees first."
                });
            }

            var courseName = db.Lookups.Where(x => x.LookupId == courseTracking.LookupId)
                .Select(x => x.Description).FirstOrDefault() ?? "Training course";
            int successCount = 0;

            foreach (var empId in trainees)
            {
                var userId = UserInformationHelper.GetEmployeeUserId(empId);
                var fullName = UserInformationHelper.GetEmployeeFullNameById(empId);

                if (string.IsNullOrWhiteSpace(userId)) continue;

                var notification = new ExceedERP.Core.Domain.Common.Notification
                {
                    SentTo = userId,
                    Title = "📘 Course Assignment Notification",
                    Details = $"Dear {fullName}, you have been assigned to {courseName} from {courseTracking.From:d} to {courseTracking.To:d}.",
                    Date = DateTime.Now
                };

                db.Notifications.Add(notification);
                successCount++;
            }

            db.SaveChanges();

            return Json(new
            {
                Success = successCount > 0,
                Message = $"{successCount} of {trainees.Count} assigned employee(s) notified. Employees without a linked user account were skipped."
            });
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
