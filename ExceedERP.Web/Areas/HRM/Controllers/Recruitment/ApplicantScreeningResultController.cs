using System;
using System.Collections.Generic;

using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using ExceedERP.Core.Domain;
using ExceedERP.Core.Domain.Common;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Core.Domain.HRM.RecruitmentManagment;
using ExceedERP.DataAccess.Context;
using ExceedERP.Web.Controllers;
using ExceedERP.Helpers.Common;
using ExceedERP.Core.Domain.Common.HRM;
using ExceedERP.Web.Helpers;
using ExceedERP.Core.Domain.HRM.EmployeeDetail;
using ExceedERP.Core.Domain.HRM.TrainingEducation;
using ExceedERP.Helpers.HR;

namespace ExceedERP.Web.Areas.HRM.Controllers.Recruitment
{

    [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRRecruitmentUser)]
    public class ApplicantScreeningResultController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        public ActionResult Index()
        {
            PopulateViewData();
            return View();
        }
        private void PopulateViewData()
        {
            List<Vacancy> list = new List<Vacancy>();
            var vacancies = db.VaccancyPlans.ToList();

            ViewData["Vacancy"] = db.VaccancyPlans.Select(x=>new { x.VacancyId,x.VaccancyCode}).AsQueryable(); ;
            var jobtitles = db.Lookups.Where(x => x.LookupType == LookUpTypes.JOB_TITLE).Select(x=>new { x.LookupId,x.Description}).AsQueryable();
            ViewData["JobTitle"] = jobtitles;

            ViewData["branch"] = db.Branch.AsQueryable();

        }
        public decimal GetTotalResult(int id)
        {
            return GetTotalResult(db, id);
        }

        internal static decimal GetTotalResult(ExceedDbContext context, int applicantScreeningId)
        {
            return context.ApplicantExamResult
                .Where(x => x.ApplicantScreeningId == applicantScreeningId)
                .Sum(x => (decimal?)x.CurrentResult) ?? 0;
        }

        public string PassOrFail(int applicantScreeningId, int vacancyId)
        {
            var screening = db.ApplicantScreenings.Find(applicantScreeningId);
            return screening == null ? "Fail" : PassOrFail(db, applicantScreeningId, vacancyId, GetTotalResult(applicantScreeningId));
        }

        internal static string PassOrFail(ExceedDbContext context, int applicantScreeningId, int vacancyId, decimal total)
        {
            var passSetting = context.RecruitmentApplicantPassSettings.FirstOrDefault(x => x.VacancyId == vacancyId);
            var examMaximum = context.ApplicantExamResult
                .Where(x => x.ApplicantScreeningId == applicantScreeningId)
                .Sum(x => (decimal?)x.SettingValue) ?? 0;

            return FormatPassResult(passSetting?.MeetsPassScore(total, examMaximum));
        }

        private static string FormatPassResult(bool? passed)
        {
            if (!passed.HasValue)
                return "Check Pass Setting";

            return passed.Value ? "Pass" : "Fail";
        }

        [HttpGet]
        public ActionResult Print(int id)
        {
            var screening = db.ApplicantScreenResults.AsNoTracking().SingleOrDefault(x => x.ApplicantScreenResultId == id);
            if (screening == null) return HttpNotFound();

            var applicants = db.ApplicantScreenings.AsNoTracking().Where(x => x.ApplicantScreenResultId == id);
            var applicantIds = applicants.Select(x => x.ApplicantScreeningId);
            var scores = db.ApplicantExamResult.Where(x => applicantIds.Contains(x.ApplicantScreeningId))
                .GroupBy(x => x.ApplicantScreeningId)
                .Select(group => new
                {
                    Id = group.Key,
                    Total = group.Sum(x => x.CurrentResult),
                    Maximum = group.Sum(x => x.SettingValue)
                }).ToDictionary(x => x.Id);
            var passSetting = db.RecruitmentApplicantPassSettings.FirstOrDefault(x => x.VacancyId == screening.VacancyId);
            var rows = applicants.OrderBy(x => x.ApplicantName).ThenBy(x => x.ApplicantScreeningId).ToList();
            foreach (var row in rows)
            {
                scores.TryGetValue(row.ApplicantScreeningId, out var score);
                row.TotalResult = score?.Total ?? 0;
                row.PassOrFail = FormatPassResult(passSetting?.MeetsPassScore(row.TotalResult, score?.Maximum ?? 0));
            }

            ViewData["VacancyCode"] = db.VaccancyPlans.Where(x => x.VacancyId == screening.VacancyId)
                .Select(x => x.VaccancyCode).FirstOrDefault();
            ViewData["JobTitle"] = GetJobTitle(screening.VacancyId);
            return View(rows);
        }

        public int GetVacancyId(int applicantScreenResultId)
        {

            var appScreenResult = db.ApplicantScreenResults.FirstOrDefault(x => x.ApplicantScreenResultId == applicantScreenResultId);
            if (appScreenResult != null)
            {
                return appScreenResult.VacancyId;
            }

            return 0;
        }
        public ActionResult ApplicantScreening_Read([DataSourceRequest]DataSourceRequest request, int id)
        {

            var applicantDetail = db.ApplicantScreenings.Where(x => x.ApplicantScreenResultId == id).ToList();
            var vacancyId = GetVacancyId(id);

            DataSourceResult result = applicantDetail.ToDataSourceResult(request, screening =>
            {
                var total = GetTotalResult(screening.ApplicantScreeningId);
                return new
                {
                    screening.ApplicantName,
                    screening.Age,
                    screening.ApplicantScreenResultId,
                    screening.ApplicantScreeningId,
                    screening.ApplicantDetailId,
                    screening.Sex,
                    screening.Address,
                    screening.IsProfileGenerated,
                    screening.GeneratedEmployeeId,
                    GeneratedEmployeeCode = GetGeneratedEmployeeCode(screening),
                    TotalResult = total,
                    PassOrFail = PassOrFail(db, screening.ApplicantScreeningId, vacancyId, total)
                };
            });

            return Json(result);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantScreening_Update([DataSourceRequest]DataSourceRequest request, ApplicantScreening screening)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {
                var screen = db.ApplicantScreenings.FirstOrDefault(x => x.ApplicantScreeningId == screening.ApplicantScreeningId);
                if (screen != null)
                {


                    db.Entry(screen).State = EntityState.Modified;
                    db.SaveChanges();
                }

            }

            return Json(new[] { screening }.ToDataSourceResult(request, ModelState));
        }

        /// <summary>
        /// ////////////////////////////////////////////////////
        /// </summary>
        /// <param name="Applicant screening result"></param>
        /// <returns></returns>

        public string GetJobTitle(int vacId)
        {
            var vacancy = db.VaccancyPlans.FirstOrDefault(x => x.VacancyId == vacId);
            if (vacancy != null)
            {
                var look = db.Lookups.FirstOrDefault(x => x.LookupId == vacancy.JobTitle && x.LookupType == LookUpTypes.JOB_TITLE);
                if (look != null)
                {
                    return look.Description;
                }
            }
            return "";
        }
        public string GetLocation(int vacId)
        {
            var vacancy = db.VaccancyPlans.FirstOrDefault(x => x.VacancyId == vacId);
            if (vacancy != null)
            {
                //var location = db.BranchLocations.FirstOrDefault(x => x.BranchLocationId == vacancy.Location);
                //if (location != null)
                //{
                //    return location.Name;
                //}
            }
            return "";
        }
        [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRAdmin, HrmConstants.HRRecruitmentUser)]
        public ActionResult ApplicantScreeningResult_Read([DataSourceRequest]DataSourceRequest request)
        {

            var applicantScreenResults = db.ApplicantScreenResults.ToList();
            DataSourceResult result = applicantScreenResults.ToDataSourceResult(request, applicant => new
            {
                VacancyId = applicant.VacancyId,
                ApplicantScreenResultId = applicant.ApplicantScreenResultId,
                JobTitle = GetJobTitle(applicant.VacancyId),
                Location = GetLocation(applicant.VacancyId),
                Remark = applicant.Remark,
            });

            return Json(result);
        }

        [AuthorizeRoles(HrmConstants.HRRecruitmentUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantScreeningResult_Create([DataSourceRequest]DataSourceRequest request, ApplicantScreenResult applicantScreeningResult)
        {

            if (ModelState.IsValid)
            {
                var entity = new ApplicantScreenResult
                {
                    VacancyId = applicantScreeningResult.VacancyId,
                    Remark = applicantScreeningResult.Remark,
                };

                db.ApplicantScreenResults.Add(entity);
                db.SaveChanges();


            }

            return Json(new[] { applicantScreeningResult }.ToDataSourceResult(request, ModelState));
        }

        [AuthorizeRoles(HrmConstants.HRRecruitmentUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantScreeningResult_Update([DataSourceRequest]DataSourceRequest request, ApplicantScreenResult applicantScreeningResult)
        {
            ModelState.Clear();
            if (ModelState.IsValid)
            {

                var entity = new ApplicantScreenResult
                {
                    VacancyId = applicantScreeningResult.VacancyId,
                    ApplicantScreenResultId = applicantScreeningResult.ApplicantScreenResultId,
                    Remark = applicantScreeningResult.Remark,
                };
                db.ApplicantScreenResults.Attach(entity);
                db.Entry(entity).State = EntityState.Modified;
                db.SaveChanges();


            }

            return Json(new[] { applicantScreeningResult }.ToDataSourceResult(request, ModelState));
        }

        [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRAdmin)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantScreeningResult_Destroy([DataSourceRequest]DataSourceRequest request, ApplicantScreenResult applicantScreeningResult)
        {
            if (ModelState.IsValid)
            {
                var entity = new ApplicantScreenResult
                {
                    VacancyId = applicantScreeningResult.VacancyId,
                    ApplicantScreenResultId = applicantScreeningResult.ApplicantScreenResultId,
                    Remark = applicantScreeningResult.Remark,
                };
                #region delete log
                UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name, "Deleted applicant  screening result information of applicant" + applicantScreeningResult.ApplicantScreenResultId);
                #endregion
                db.ApplicantScreenResults.Attach(entity);
                db.ApplicantScreenResults.Remove(entity);
                db.SaveChanges();
            }

            return Json(new[] { applicantScreeningResult }.ToDataSourceResult(request, ModelState));
        }
        #region Generate applicants 
        //public string GenerateApplicants(string vacancyId)
        //{
        //    int vacId = Convert.ToInt32(vacancyId);

        //    var applicantRegistrationn = db.ApplicantRegistration.FirstOrDefault(x => x.VacancyId == vacId);
        //    if (applicantRegistrationn != null)
        //    {
        //        var checkExistance = db.ApplicantScreenings.Where(x => x.VacancyId == vacId).ToList();

        //        var applicantDetails = db.ApplicantDetails.Where(x => x.ApplicantRegistrationId == applicantRegistrationn.ApplicantRegistrationId).ToList();
        //        if (applicantDetails.Count() > checkExistance.Count())
        //        {
        //            foreach (var app in applicantDetails)
        //            {
        //                var check = db.ApplicantScreenings.FirstOrDefault(x=>x.ApplicantDetailId == app.ApplicantDetailId);
        //                if (check == null)
        //                {
        //                    var applicant = new ApplicantScreening();

        //                    applicant.ApplicantDetailId = app.ApplicantDetailId;
        //                    applicant.Age = app.Age;
        //                    applicant.Address = app.Address;
        //                    applicant.Sex = app.Sex;
        //                    applicant.ApplicantName = app.ApplicantName;

        //                    db.ApplicantScreenings.Add(applicant);
        //                    db.SaveChanges();
        //                }
        //            }
        //            return "successfully generated";

        //        }
        //        else
        //        {
        //            return "applicant for this job title already generated";
        //        }
        //    }
        //    else
        //    {
        //        // string message = "no employess are recoreded in this code";
        //        // return new JavaScriptResult() { Script = "alert('" + message + "');" };
        //        return "No applicant recoreded in this vacancy code";
        //    }

        //}
        #endregion
        #region generate screening value 
        //public bool GenerateScreeningValues(string screeningId)
        //{
        //    bool rtrn = false;

        //    int applicantScreeningId = Convert.ToInt32(screeningId);
        //    var applicantScreeening = db.ApplicantScreenings.FirstOrDefault(x => x.ApplicantScreeningId == applicantScreeningId);
        //    if (applicantScreeening != null)
        //    {
        //        var vacancy = db.VaccancyPlans.FirstOrDefault(x => x.VacancyId == applicantScreeening.VacancyId);
        //        if (vacancy != null)
        //        {
        //            if (vacancy.RecruSource == RecruitmentSource.EXTERNAL)
        //            {
        //                var screeningSettings = db.Configurations.Where(c => c.Category == "Recruitment_External").ToList().Count();
        //                var screeningresult = db.ApplicantScreenResult.Where(x => x.ApplicantScreeningId == applicantScreeningId).ToList().Count();
        //                if (screeningSettings > screeningresult)
        //                {

        //                    var configurations = db.Configurations.Where(c => c.Category == "Recruitment_External").ToList();
        //                    foreach (var conf in configurations)
        //                    {
        //                        var appResult = db.ApplicantScreenResult.FirstOrDefault(x => x.ApplicantScreeningId == applicantScreeningId && x.Criteria == conf.Attribute);
        //                        if (appResult == null)
        //                        {
        //                            var result = new ApplicantScreenResult();

        //                            result.Criteria = conf.Attribute;
        //                            result.SettingValue = Convert.ToDecimal(conf.CurrentValue);
        //                            result.CurrentResult = 0;
        //                            result.ApplicantScreeningId = applicantScreeningId;

        //                            db.ApplicantScreenResult.Add(result);
        //                            db.SaveChanges();
        //                        }
        //                        else
        //                        {
        //                            appResult.Criteria = conf.Attribute;
        //                            appResult.SettingValue = Convert.ToDecimal(conf.CurrentValue);

        //                            db.Entry(appResult).State = EntityState.Modified;
        //                            db.SaveChanges();
        //                        }

        //                    }

        //                    rtrn = true;

        //                }

        //                var externalSetting = db.ExamTypeSettings.Where(x => x.ExamSource == ExamSource.External).ToList().Count();
        //                var examresult = db.ApplicantExamResult.Where(x => x.ApplicantScreeningId == applicantScreeningId).ToList().Count;
        //                if (externalSetting > examresult)
        //                {
        //                    var examTypes = db.ExamTypeSettings.Where(x => x.ExamSource == ExamSource.External).ToList();

        //                    foreach (var res in examTypes)
        //                    {
        //                        var app = db.ApplicantExamResult.FirstOrDefault(x => x.ApplicantScreeningId == applicantScreeningId && x.Criteria == res.ExamType.ToString());
        //                        if (app == null)
        //                        {
        //                            var result = new ApplicantExamResult();

        //                            result.Criteria = res.ExamType.ToString();
        //                            result.SettingValue = res.SettingVlaue;
        //                            result.CurrentResult = 0;
        //                            result.ApplicantScreeningId = applicantScreeningId;

        //                            db.ApplicantExamResult.Add(result);
        //                            db.SaveChanges();
        //                        }
        //                        else
        //                        {
        //                            app.Criteria = res.ExamType.ToString();
        //                            app.SettingValue = res.SettingVlaue;

        //                            db.Entry(app).State = EntityState.Modified;
        //                            db.SaveChanges();
        //                        }
        //                    }
        //                    rtrn = true;
        //                }
        //            }

        //        }

        //    }

        //    return rtrn;
        //}
        #endregion
        public JsonResult FilterApplicant(int vacancyId)
        {
            //var applicantScreening = db.ApplicantScreenings.Where(x=>x.VacancyId == vacancyId).ToList();

            //return Json(applicantScreening);
            return null;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GenerateApplicants(int vacancyId)
        {
            try
            {
                var vacancy = db.VaccancyPlans.Find(vacancyId);
                if (vacancy == null || vacancy.RecruSource != RecruitmentSource.EXTERNAL)
                    return Json(new { status = "Fail", message = "Select an external vacancy." });

                using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    var registrations = db.ApplicantRegistration.Where(x => x.VacancyId == vacancyId)
                        .Select(x => x.ApplicantRegistrationId);
                    var applicants = db.ApplicantDetails
                        .Where(x => registrations.Contains(x.ApplicantRegistrationId))
                        .ToList();

                    if (applicants.Count == 0)
                        return Json(new { status = "Fail", message = "No applicants are registered for this vacancy." });

                    var examSettings = ApplicantExamResultController.GetExternalExamSettings(db);
                    if (examSettings.Count == 0)
                        return Json(new { status = "Fail", message = "Configure at least one external exam type before generating results." });

                    var result = db.ApplicantScreenResults.FirstOrDefault(x => x.VacancyId == vacancyId);
                    if (result == null)
                    {
                        result = new ApplicantScreenResult { VacancyId = vacancyId };
                        db.ApplicantScreenResults.Add(result);
                        db.SaveChanges();
                    }

                    var rows = db.ApplicantScreenings.Where(x => x.ApplicantScreenResultId == result.ApplicantScreenResultId)
                        .ToList().ToLookup(x => x.ApplicantDetailId);

                    foreach (var applicant in applicants)
                    {
                        var row = rows[applicant.ApplicantDetailId].FirstOrDefault();
                        if (row == null)
                        {
                            row = new ApplicantScreening
                            {
                                ApplicantScreenResultId = result.ApplicantScreenResultId,
                                ApplicantDetailId = applicant.ApplicantDetailId,
                                ApplicantName = applicant.ApplicantName,
                                Address = applicant.Address,
                                Sex = applicant.Sex,
                                Age = applicant.Age
                            };
                            db.ApplicantScreenings.Add(row);
                            db.SaveChanges();
                        }

                        ApplicantExamResultController.AddMissingExamRows(db, row.ApplicantScreeningId, examSettings);
                        db.SaveChanges();
                    }

                    transaction.Commit();
                }

                return Json(new { status = "OK", message = "Applicant exam result rows generated successfully." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Could not generate external applicant results for vacancy {0}: {1}", vacancyId, ex);
                return Json(new { status = "Fail", message = "Could not generate applicant results. Check the exam setup and try again." });
            }
        }

        private string GetGeneratedEmployeeCode(ApplicantScreening screening)
        {
            if (!screening.GeneratedEmployeeId.HasValue)
                return null;

            var employeeId = screening.GeneratedEmployeeId.Value;
            return db.Person_Employee.Where(x => x.EmployeeId == employeeId)
                .Select(x => x.EmployeeCode).FirstOrDefault();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GenerateProfile(int applicantScreeningId)
        {
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var applicantScreening = db.ApplicantScreenings
                    .FirstOrDefault(x => x.ApplicantScreeningId == applicantScreeningId);

                if (applicantScreening == null)
                {
                    return Json(new
                    {
                        Status = "FAIL",
                        Message = "Employee not found."
                    });
                }

                if (applicantScreening.IsProfileGenerated)
                {
                    return Json(new
                    {
                        Status = "FAIL",
                        Message = "Profile already generated. Employee code: " + (GetGeneratedEmployeeCode(applicantScreening) ?? "Unavailable (previously generated profile has no employee link).")
                    });
                }

                var vacancyId = GetVacancyId(applicantScreening.ApplicantScreenResultId);
                var examResult = PassOrFail(db, applicantScreeningId, vacancyId, GetTotalResult(applicantScreeningId));
                if (examResult != "Pass")
                    return Json(new { Status = "FAIL", Message = "Profile creation requires a passing exam result. Current result: " + examResult });

                var names = applicantScreening.ApplicantName?
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                var fName = names?.Length > 0 ? names[0] : "Unknown";
                var mName = names?.Length > 1 ? names[1] : "Unknown";
                var lName = names?.Length > 2 ? names[2] : "Unknown";

                var currentDate = DateTime.Now;
                var birthDate = currentDate.AddYears(-applicantScreening.Age);

                var employeeCode = ExceedERP.Web.Areas.HRM.Controllers.Profile.EmployeeProfileController.GenerateEmployeeCode(db, currentDate);
                for (var attempt = 0; attempt < 100 && !string.IsNullOrWhiteSpace(employeeCode)
                    && db.Person_Employee.Any(x => x.EmployeeCode == employeeCode); attempt++)
                {
                    var nextCode = ExceedERP.Web.Areas.HRM.Controllers.Profile.EmployeeProfileController.GenerateEmployeeCode(db, currentDate);
                    if (string.Equals(nextCode, employeeCode, StringComparison.OrdinalIgnoreCase)) break;
                    employeeCode = nextCode;
                }

                if (!string.IsNullOrWhiteSpace(employeeCode) && db.Person_Employee.Any(x => x.EmployeeCode == employeeCode))
                {
                    return Json(new { Status = "FAIL", Message = "The generated employee code is already assigned. Check the employee code settings." });
                }

                var profile = new Person_Employee
                {
                    EmployeeCode = string.IsNullOrWhiteSpace(employeeCode) ? "Not Generated" : employeeCode,

                    FirstNameEnglish = fName,
                    FirstName = fName,

                    MiddleNameEnglish = mName,
                    MiddleName = mName,

                    LastNameEnglish = lName,
                    LastName = lName,

                    Gender = applicantScreening.Sex,
                    Region = 0,
                    Religion = 0,
                    Status = 0,
                    IsActive = true,

                    DateCreated = currentDate,
                    DateOfBirth = birthDate,
                    HiredDate = currentDate,

                    HiredDateAmharic = XAPI.EthiopicDateTime.GetEthiopicDate(
                        currentDate.Day,
                        currentDate.Month,
                        currentDate.Year),

                    DateOfBirthAm = XAPI.EthiopicDateTime.GetEthiopicDate(
                        birthDate.Day,
                        birthDate.Month,
                        birthDate.Year)
                };

                db.Person_Employee.Add(profile);
                db.SaveChanges();

                var appEducations = db.ApplicantEducation
                    .Where(x => x.ApplicantDetailId == applicantScreening.ApplicantDetailId)
                    .ToList();

                foreach (var edu in appEducations)
                {
                    var education = new Education
                    {
                        EduLevel = edu.EducationLevelSettingId,
                        EduField = edu.EducationFieldSettingId,
                        OrganizationName = edu.EducationInstitution??"x",
                        OrgAddress = edu?.Remark??"AA",
                        EmployeeId = profile.EmployeeId,
                        From = edu.GraduationDate,
                        To = edu.GraduationDate.HasValue? edu.GraduationDate.Value:DateTime.Now
                    };

                    db.Education.Add(education);
                }

                var appExperiences = db.ApplicantExperience
                    .Where(x => x.ApplicantDetailId == applicantScreening.ApplicantDetailId)
                    .ToList();

                foreach (var exp in appExperiences)
                {
                    if (!exp.From.HasValue || !exp.To.HasValue)
                        continue;

                    var experience = new Experience
                    {
                        EmployeeId = profile.EmployeeId,
                        OrgFullAddress = "Hiring Company",
                        Organozation = "Hiring Company",
                        ClearanceDateTime = currentDate,

                        From = exp.From.Value,
                        FromExAmharic = HrHelper.GetECDate(exp.From.Value),

                        To = exp.To.Value,
                        ToExAmharic = HrHelper.GetECDate(exp.To.Value)
                    };

                    db.Experiences.Add(experience);
                }

                applicantScreening.IsProfileGenerated = true;
                applicantScreening.GeneratedEmployeeId = profile.EmployeeId;

                db.Entry(applicantScreening).State = EntityState.Modified;

                db.SaveChanges();

                transaction.Commit();
                return Json(new
                {
                    Status = "SUCCESS",
                    Message = "Profile generated successfully. Employee code: " + profile.EmployeeCode
                });
            }
        }
        //public JsonResult GenerateProfile(int applicantScreeningId)
        //{
        //    var applicantScreening = db.ApplicantScreenings.FirstOrDefault(x => x.ApplicantScreeningId == applicantScreeningId);
        //    if(applicantScreening == null)
        //    {
        //        return Json(new
        //        {
        //            Status = "FAIL",
        //            Message = "Employee not found."
        //        });
        //    }
        //    if (applicantScreening.IsProfileGenerated)
        //    {
        //        return Json(new
        //        {
        //            Status = "FAIL",
        //            Message = "already Generating."
        //        });

        //    }
        //    var names = (applicantScreening.ApplicantName ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        //    if (names.Length < 2)
        //    {
        //        return Json(new
        //        {
        //            Status = "FAIL",
        //            Message = "Applicant name must contain at least First Name and Middle Name."
        //        });
        //    }

        //    var fName = names[0];
        //    var mName = names[1];
        //    var lName = names.Length > 2 ? names[2] : "Unknown";
        //    if (applicantScreening != null)
        //    {
        //        var profile = new Person_Employee();


        //        profile.EmployeeCode = "Not Generated";
        //        profile.FirstNameEnglish = fName;
        //        profile.FirstName = fName;
        //        profile.MiddleNameEnglish = mName;
        //        profile.MiddleName = mName;
        //        profile.LastNameEnglish = lName;
        //        profile.LastName = lName;
        //        profile.Gender = applicantScreening.Sex;
        //        profile.Region = 0;
        //        profile.Religion = 0;
        //        profile.Status = 0;
        //        profile.IsActive = true;
        //        //if (applicantScreening.Sex == Gender.MALE)
        //        //{
        //        //     profile.Gender = Gender.MALE;
        //        //}
        //        //else if (applicantScreening.Sex == Gender.FEMALE)
        //        //{
        //        //     profile.Gender = Gender.FEMALE;
        //        //}

        //        profile.DateCreated = DateTime.Now;
        //        DateTime currentDate = DateTime.Now;

        //        // Calculate birth date by subtracting age from current date
        //        DateTime birthDate = currentDate.AddYears(-applicantScreening.Age);
        //        profile.DateOfBirth = birthDate;
        //        // profile.EffectiveDate = DateTime.Now;
        //        profile.HiredDate = DateTime.Now;
        //        //profile.OrginalHiredDate = DateTime.Now;
        //        //profile.TerminationDate = DateTime.Now;
        //        profile.HiredDateAmharic = XAPI.EthiopicDateTime.GetEthiopicDate(DateTime.Now.Day, DateTime.Now.Month, DateTime.Now.Year);
        //        profile.DateOfBirthAm = XAPI.EthiopicDateTime.GetEthiopicDate(birthDate.Day, birthDate.Month, birthDate.Year);
        //        db.Person_Employee.Add(profile);
        //        db.SaveChanges();

        //        var appEducations = db.ApplicantEducation.Where(x => x.ApplicantDetailId == applicantScreening.ApplicantDetailId).ToList();
        //        foreach (var edu in appEducations)
        //        {
        //            var education = new Education();

        //            education.EduLevel = edu.EducationLevelSettingId;
        //            education.EduField = edu.EducationFieldSettingId;
        //            education.EmployeeId = profile.EmployeeId;
        //            education.OrganizationName = edu.EducationInstitution;

        //            db.Education.Add(education);
        //            db.SaveChanges();

        //        }

        //        var appExperiences = db.ApplicantExperience.Where(x => x.ApplicantDetailId == applicantScreening.ApplicantDetailId).ToList();
        //        foreach (var exp in appExperiences)
        //        {
        //            var experience = new Experience();

        //            //experience.Type = exp.OrganizationType;
        //            //experience.Jobtitle = exp.JobTitleId;
        //            experience.EmployeeId = profile.EmployeeId;
        //            experience.OrgFullAddress = "Hiring Campany";
        //            experience.Organozation = "Hiring Campnay";
        //            experience.ClearanceDateTime =  DateTime.Now;
        //            experience.From =  exp.From.Value;
        //            experience.FromExAmharic = XAPI.EthiopicDateTime.GetEthiopicDate(exp.From.Value.Day, exp.From.Value.Month, exp.From.Value.Year); 
        //            experience.To =  exp.To.Value;
        //            experience.ToExAmharic = XAPI.EthiopicDateTime.GetEthiopicDate(exp.To.Value.Day, exp.To.Value.Month, exp.To.Value.Year);
        //            experience.EmployeeId = profile.EmployeeId;

        //            db.Experiences.Add(experience);
        //            db.SaveChanges();

        //        }
        //        /// change status //// 
        //        /// 
        //        applicantScreening.IsProfileGenerated = true;

        //        db.Entry(applicantScreening).State = EntityState.Modified;
        //        db.SaveChanges();


        //        return "true";
        //    }
        //    return "false";
        //}
        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
