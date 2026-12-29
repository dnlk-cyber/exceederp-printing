using ExceedERP.Core.Domain;
using ExceedERP.Core.Domain.Common;
using ExceedERP.Core.Domain.HRM.RecruitmentManagment;
using ExceedERP.DataAccess.Context;
using ExceedERP.Helpers.Common;
using ExceedERP.Helpers.HR;
using ExceedERP.Web.Areas.HRM.Models;
using ExceedERP.Web.Controllers;
using ExceedERP.Web.Helpers;
using ExceedERP.Web.Models;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Configuration;
using System.Web.Mvc;

namespace ExceedERP.Web.Areas.HRM.Controllers.Recruitment
{

    [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRRecruitmentUser)]
    public class ApplicantRegistrationController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        public static string FullName { get; set; }
        public static decimal EduLevel { get; set; }
        public static decimal EduField { get; set; }
        public static decimal RelevantExp { get; set; }
        public static decimal RelatedExp { get; set; }
        //public static decimal Gender { get; set; }
        public static decimal Disabliy { get; set; }
        public static decimal Profile { get; set; }
        public static decimal Training { get; set; }
        public static decimal Dicipline { get; set; }
        public static DateTime RegistnDate { get; set; }
        public static DateTime EndDate { get; set; }
        public static string RegistnDateAm { get; set; }
        public ActionResult Index()
        {
            PopulateViewData();
            return View();
        }

        [HttpGet]
        public ActionResult PrintRegisteredApplicants(int id)
        {
            var registration = db.ApplicantRegistration.Find(id);
            if (registration == null) return HttpNotFound();

            var vacancy = db.VaccancyPlans.Find(registration.VacancyId);
            if (vacancy == null) return HttpNotFound();

            var registrationIds = db.ApplicantRegistration.Where(x => x.VacancyId == vacancy.VacancyId)
                .Select(x => x.ApplicantRegistrationId);
            var names = db.ApplicantDetails.Where(x => registrationIds.Contains(x.ApplicantRegistrationId))
                .OrderBy(x => x.ApplicantName).ThenBy(x => x.ApplicantDetailId)
                .Select(x => x.ApplicantName).ToList();

            var company = db.Companies.Where(x => x.Category == "0").OrderBy(x => x.MainCompanyId)
                .Select(x => new { x.MainCompanyId, x.TradeName, x.AmharicName }).FirstOrDefault();
            if (company != null)
            {
                ViewData["CompanyName"] = company.TradeName;
                ViewData["CompanyAmharicName"] = company.AmharicName;
                var reference = company.MainCompanyId.ToString();
                var logo = db.Attachments.Where(x => x.Reference == reference && x.ReferenceType == AttachmentType.LOGO)
                    .Select(x => x.BinaryFile).FirstOrDefault();
                if (logo != null && logo.Length > 0)
                {
                    try
                    {
                        using (var input = new MemoryStream(logo))
                        using (var image = System.Drawing.Image.FromStream(input))
                        using (var png = new MemoryStream())
                        {
                            image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                            ViewData["Logo"] = "data:image/png;base64," + Convert.ToBase64String(png.ToArray());
                        }
                    }
                    catch (ArgumentException)
                    {
                        System.Diagnostics.Trace.TraceWarning("Invalid logo for company {0}.", company.MainCompanyId);
                    }
                }
            }

            ViewData["VacancyCode"] = vacancy.VaccancyCode;
            ViewData["JobTitle"] = registration.JobtitleName;
            return View(names);
        }

        //[HttpGet]
        //public async Task<ActionResult> ImportApplicantsFromAPIexisted(int id,int regId)
        //{
        //    var vaccancy = db.VaccancyPlans.Find(id);
        //    if (vaccancy == null || string.IsNullOrEmpty(vaccancy.VaccancyCode))
        //    {
        //        return Json(new { success = true, Message = "vacancy code not found" }, JsonRequestBehavior.AllowGet);

        //    }
        //    //string code = vaccancy.VaccancyCode;
        //    string code = "Ext-CO-36-2025";
        //    string apiUrl = $"https://jobs.occ-oro.com/api/occ-vacancies/vacancy/{code}";
        //    string token = "bFAH1ZJmU6oGTr4EXBywPGft73LaYVxWIgQOzjAp5nMbkdqRLEu8vctFhK2sXeMliDTgNJr7V9CWoYZUBpxA3qS0nf4MYhwKE";

        //    VacancyResponseDto vacancyResponse;
        //    try
        //    {

        //        using (var client = new HttpClient())
        //        {
        //            client.DefaultRequestHeaders.Authorization =
        //                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        //            var response = await client.GetAsync(apiUrl);

        //            if (!response.IsSuccessStatusCode)
        //            {
        //                return Json(new { success = false, Message = "Failed to fetch API data" }, JsonRequestBehavior.AllowGet);
        //            }

        //            var json = await response.Content.ReadAsStringAsync();
        //            vacancyResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<VacancyResponseDto>(json);
        //        }

        //        if (vacancyResponse?.Data?.Vacancy?.Applicants == null ||!vacancyResponse.Data.Vacancy.Applicants.Any())
        //        {
        //            return Json(new { success = false, Message = "No applicants found from API" }, JsonRequestBehavior.AllowGet);
        //        }



        //        foreach (var applicantDto in vacancyResponse.Data.Vacancy.Applicants)
        //        {
        //            // ---------- Applicant Detail ----------
        //            var applicantDetail = new ApplicantDetail
        //            {
        //                ApplicantRegistrationId = regId,
        //                ApplicantName = applicantDto.First_Name+" "+ applicantDto.Middle_Name+" "+ applicantDto.Last_Name,
        //                Sex = ParseGender(applicantDto.Sex),
        //                Age =ToInt(applicantDto.Age),
        //                Address = applicantDto.Address,
        //                Training = applicantDto.Training,
        //                VacancyCode = code,
        //                Description = applicantDto.Description,
        //                Language = Enum.TryParse<Languages>(applicantDto.Language, true, out var parsedLang) ? parsedLang : 0,
        //                FilePath = applicantDto.FilePath,
        //                FileName = applicantDto.FileName
        //            };
        //            db.ApplicantDetails.Add(applicantDetail);
        //            db.SaveChanges();

        //            // ---------- Applicant Education ----------
        //            foreach (var edu in applicantDto.Education)
        //            {
        //                var applicantEducation = new ApplicantEducation
        //                {
        //                    ApplicantRegistrationId = applicantDto.Application_Id,
        //                    ApplicantDetailId = applicantDetail.ApplicantDetailId,
        //                    EducationLevelSettingId = 0,
        //                    EducationFieldSettingId = 0,
        //                    EducationInstitution = edu.Institution,
        //                    GraduationDate = null,
        //                    CGPA = ToDecimal(edu.GPA),
        //                    Remark = null
        //                };
        //                db.ApplicantEducation.Add(applicantEducation);
        //            }

        //            // ---------- Applicant Experience ----------
        //            foreach (var exp in applicantDto.Experiences)
        //            {
        //                var applicantExperience = new ApplicantExperience
        //                {
        //                    ApplicantRegistrationId = applicantDto.Application_Id,
        //                    ApplicantDetailId = applicantDetail.ApplicantDetailId,
        //                    OrganizationType = Enum.TryParse<OrganizationType>(exp.OrganizationType, true, out var parsed)? parsed: 0,
        //                    JobTitleId = 0,
        //                    Year = 0,
        //                    OrganizationName = exp.Company,
        //                    From = exp.Start_Date,
        //                    FromAm = exp.FromAm,
        //                    To = exp.End_Date,
        //                    ToAm = exp.ToAm,
        //                    Remark = exp.Remark,
        //                    TotalExperience = exp.TotalExperience
        //                };
        //                db.ApplicantExperience.Add(applicantExperience);
        //            }

        //            db.SaveChanges();
        //        }

        //        return Json(new { success = true, Message = "Applicants imported successfully" }, JsonRequestBehavior.AllowGet);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, Message = "Error: " + ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}

        [HttpGet]
        public async Task<ActionResult> ImportApplicantsFromAPI(int vacancyId, int registrationId)
        {
            try
            {
                // -------------------- Validate Vacancy --------------------
                var vacancy = db.VaccancyPlans.Find(vacancyId);

                if (vacancy == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "The selected vacancy could not be found."
                    }, JsonRequestBehavior.AllowGet);
                }
                

                if (!vacancy.IsActive)
                {
                    return Json(new
                    {
                        success = false,
                        message = "The selected vacancy has already expired. Please modify it."
                    }, JsonRequestBehavior.AllowGet);
                }


                string vacancyCode = vacancy.VaccancyCode;

                string token = WebConfigurationManager.AppSettings["VacancyJwtToken"];
                string username = WebConfigurationManager.AppSettings["VacancyJwtUsername"];
                string password = WebConfigurationManager.AppSettings["VacancyJwtPassword"];
                string vacancyApiUrl = WebConfigurationManager.AppSettings["VacancyApiUrl"];
                string apiUrl = $"{vacancyApiUrl}/{vacancyCode}";
               // string token = "bFAH1ZJmU6oGTr4EXBywPGft73LaYVxWIgQOzjAp5nMbkdqRLEu8vctFhK2sXeMliDTgNJr7V9CWoYZUBpxA3qS0nf4MYhwKE";

                VacancyResponseDto apiResponse;

                // -------------------- Call External API --------------------
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
                {
                    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                    var response = await client.GetAsync(apiUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Failed to retrieve applicant data from the external recruitment system."
                        }, JsonRequestBehavior.AllowGet);
                    }

                    var jsonResult = await response.Content.ReadAsStringAsync();
                    apiResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<VacancyResponseDto>(jsonResult);
                }

                // -------------------- Validate API Response --------------------
                var jobApplications = apiResponse?.Vacancy?.JobApplications;

                if (jobApplications == null || !jobApplications.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "No applicants were found for the selected vacancy."
                    }, JsonRequestBehavior.AllowGet);
                }

                // -------------------- Import Applicants --------------------
                foreach (var application in jobApplications)
                {
                    var applicant = application.Applicant;

                    if (applicant == null)
                        continue;

                    string fullName = string.Join(" ", new[]
                    {
                        applicant.First_Name,
                        applicant.Middle_Name,
                        applicant.Last_Name
                    }.Where(x => !string.IsNullOrWhiteSpace(x)));

                    bool alreadyExists = db.ApplicantDetails.Any(x =>
                        x.ApplicantName == fullName &&
                        x.VacancyCode == vacancyCode &&
                        x.ApplicantRegistrationId == registrationId);

                    if (alreadyExists)
                        continue;
                    // ---------- Applicant Detail ----------
                    var applicantDetail = new ApplicantDetail
                    {
                        ApplicantRegistrationId = registrationId,
                        ApplicantName = fullName,
                        Sex = ParseGender(applicant.Sex),
                        Age = ToInt(applicant.Age),
                        Address = applicant.Address,
                        Training = null,
                        VacancyCode = vacancyCode,
                        Description = applicant.Description,
                        Language =  Languages.Not_Required,
                        FilePath = $"{vacancyApiUrl}/{application.Resume}",
                        FileName = Path.GetFileName(application.Resume)
                    };

                    db.ApplicantDetails.Add(applicantDetail);
                    db.SaveChanges(); 
                    // Required to generate ApplicantDetailId

                    // ---------- Applicant Education ----------
                    if (applicant.Education != null && applicant.Education.Any())
                    {
                        foreach (var edu in applicant.Education)
                        {
                            var education = new ApplicantEducation
                            {
                                ApplicantRegistrationId = registrationId,
                                ApplicantDetailId = applicantDetail.ApplicantDetailId,
                                EducationLevelSettingId = 0,
                                EducationFieldSettingId = 0,
                                EducationInstitution = edu.Institution,
                                GraduationDate = null,
                                CGPA = ToDecimal(edu.GPA),
                                Remark = edu.Level
                            };

                            db.ApplicantEducation.Add(education);
                            db.SaveChanges();
                        }
                    }

                    // ---------- Applicant Experience ----------
                    if (applicant.Experiences != null && applicant.Experiences.Any())
                    {
                        foreach (var exp in applicant.Experiences)
                        {
                            var experience = new ApplicantExperience
                            {
                                ApplicantRegistrationId = registrationId,
                                ApplicantDetailId = applicantDetail.ApplicantDetailId,
                                OrganizationType = Enum.TryParse<OrganizationType>(
                                                        exp.OrganizationType, true, out var orgType)
                                                        ? orgType
                                                        : OrganizationType.All,
                                JobTitleId = 0,
                                Year = 0,
                                OrganizationName = exp.Company,
                                From = exp.Start_Date,
                                FromAm = HrHelper.GetECDate(exp.Start_Date.Value),
                                To = exp.End_Date,
                                ToAm = HrHelper.GetECDate(exp.End_Date.Value),
                                Remark = exp.Position,
                                TotalExperience = "0"
                            };

                            db.ApplicantExperience.Add(experience);
                            db.SaveChanges();
                        }
                    }

                    
                }

                return Json(new
                {
                    success = true,
                    message = "Applicants have been imported successfully."
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "An unexpected error occurred while importing applicants.",
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        private void PopulateViewData()
        {

            var context = new ApplicationDbContext();
            var allUsers = context.Users.ToList();
            var name = allUsers.Where(X => X.UserName == User.Identity.Name).FirstOrDefault();
            if (name != null)
            {
                FullName = name.FirstName + " " + name.MiddleName + " " + name.LastName;
            }
            GetEducationFiled();
            GetEducationLevel();
            ViewData["Media"] = db.Lookups.Where(x => x.LookupType == LookUpTypes.MEDIA).AsQueryable();
            ViewData["Vacancy"] = db.VaccancyPlans.AsQueryable();
            ViewData["recruitmentVacancy"] = db.RecruitmentVacancy.AsQueryable();
            var jobtitles = db.Lookups.Where(x => x.LookupType == LookUpTypes.JOB_TITLE).AsQueryable();
            ViewData["JobTitle"] = jobtitles;
            ViewData["branch"] = db.Branch.ToList();
            ViewData["EducationLevel"] = db.Lookups.Where(x => x.LookupType == LookUpTypes.EDUCATION_LEVEL).AsQueryable();
            ViewData["EducationField"] = db.Lookups.Where(x => x.LookupType == LookUpTypes.EDUCATION_FIELD).AsQueryable();
            ViewData["ExperienceOrgType"] = db.ExperienceOrganizationTypeSettings.AsQueryable();
            ViewData["ExperienceJobTitle"] = db.ExperienceJobTitles.AsQueryable();
            ViewData["Lookups"] = db.Lookups.Where(x => x.LookupType == LookUpTypes.JOB_TITLE).AsQueryable();
            ViewData["isEthiopicDate"] = db.DatePreferenceSettings.FirstOrDefault()?.UseEthiopianDate;

        }
        public JsonResult GetJobTitle(string VacancyId)
        {
            db = new ExceedDbContext();
            var recruitVacancy = db.RecruitmentVacancy.Where(x => x.VacancyId.ToString() == VacancyId).ToList();
            List<Vacancy> titleList = new List<Vacancy>();
            if (recruitVacancy.Any())
            {
                titleList = new List<Vacancy>();
                foreach (var p in recruitVacancy)
                {
                    var detail = db.VaccancyPlans.Where(x => x.VacancyId == p.VacancyId).FirstOrDefault();
                    if (detail != null)
                    {
                        titleList.Add(detail);
                    }


                }
            }
            return Json(titleList.Select(p => new
            {
                LookupId = p.VacancyId,
                Description = p.JobTitle
            }), JsonRequestBehavior.AllowGet);

        }
        private bool CheckAppRegnValidation(int id)
        {


            #region ApplicantScreeningResult
            //var ApplicantScreenResult = db.ApplicantScreenResult.Where(x => x.ApplicantScreeningId == id && x.ReferenceType == "External").FirstOrDefault();
            //if (ApplicantScreenResult != null)
            //{

            //    ErrorMessage = "You cannot delete this Applicant .Please delete Applicant Screening result information first.";
            //    return false;


            //}
            #endregion
            #region ApplicantExamResult
            //var ApplicantExamResult = db.ApplicantExamResult.Where(x => x.ApplicantScreeningId == id && x.ReferenceType == "External").FirstOrDefault();
            //if (ApplicantExamResult != null)
            //{

            //    ErrorMessage = "You cannot delete this Applicant .Please delete Applicant Exam result information first.";
            //    return false;


            //}
            #endregion
            #region ApplicantTraining
            var ApplicantTraining = db.ApplicantTraining.Where(x => x.ApplicantRegistrationId == id).FirstOrDefault();
            if (ApplicantTraining != null)
            {
                return false;


            }
            #endregion
            #region ApplicantEducation
            var ApplicantEducation = db.ApplicantEducation.Where(x => x.ApplicantRegistrationId == id).FirstOrDefault();
            if (ApplicantEducation != null)
            {
                return false;


            }
            #endregion
            return true;
        }
        public void SetDate(string name, string value)
        {
            if (name == "RegistrationDateAm")
            {
                RegistnDateAm = value;
                var splitDate = RegistnDateAm.Split('/');
                RegistnDate = XAPI.EthiopicDateTime.GetGregorianDate(Convert.ToInt32(splitDate[0]), Convert.ToInt32(splitDate[1]), Convert.ToInt32(splitDate[2]));
            }


        }
        private void SetSettingValues()
        {
            var settings =
                db.Configurations.Where(x => x.Category == "Recruitment_External" && x.Reference == "Recruitment").ToList();
            if (settings.Any())
            {
                foreach (var s in settings)
                {
                    if (s.Attribute == "EDUCATION_LEVEL")
                    {
                        EduLevel = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "EDUCATIONAL_FIELD")
                    {
                        EduField = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "RELATED_EXPERIENCE")
                    {
                        RelatedExp = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "RELEVANT_EXPERIENCE")
                    {
                        RelevantExp = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "GENDER")
                    {
                        //Gender = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "DISABILITY")
                    {
                        Disabliy = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "PROFILE")
                    {
                        Profile = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "TRAINING")
                    {
                        Training = Convert.ToDecimal(s.CurrentValue);
                    }
                    else if (s.Attribute == "DISCIPLINE ")
                    {
                        Dicipline = Convert.ToDecimal(s.CurrentValue);
                    }
                }

            }
        }
        public JsonResult GetEducationFiled()
        {
            var lookups = db.Lookups.Where(l => l.LookupType == LookUpTypes.EDUCATION_FIELD).AsQueryable();
            ViewData["EduFiledList"] = lookups;
            return Json(lookups.Select(p => new { LookupId = p.LookupId, Description = p.Description }), JsonRequestBehavior.AllowGet);
        }
        public JsonResult GetEducationLevel()
        {
            var lookups = db.Lookups.Where(l => l.LookupType == LookUpTypes.EDUCATION_LEVEL).AsQueryable();
            ViewData["EduLevelList"] = lookups;
            return Json(lookups.Select(p => new { LookupId = p.LookupId, Description = p.Description }), JsonRequestBehavior.AllowGet);
        }
        public int GetBranch(int id)
        {
            var vacancy = db.VaccancyPlans.FirstOrDefault(x => x.VacancyId == id);
            if (vacancy != null)
            {
                var branch = db.Branch.FirstOrDefault(x => x.BranchId == vacancy.BranchId);
                if (branch != null)
                {
                    return branch.BranchId;
                }
            }
            return 0;
        }
        [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRAdmin, HrmConstants.HRRecruitmentUser)]
        public ActionResult ApplicantRegistration_Read([DataSourceRequest]DataSourceRequest request, string id)
        {
            IQueryable<ApplicantRegistration> applicantregistration = db.ApplicantRegistration;


            DataSourceResult result = applicantregistration.ToDataSourceResult(request, applicantRegistration => new
            {
                ApplicantRegistrationId = applicantRegistration.ApplicantRegistrationId,
                VacancyId = applicantRegistration.VacancyId,
                TotalResult = applicantRegistration.TotalResult,
                OrgBranchName = applicantRegistration.OrgBranchName,
                DateCreated = applicantRegistration.DateCreated,
                LastModified = applicantRegistration.LastModified,
                CreatedBy = applicantRegistration.CreatedBy,
                ModifiedBy = applicantRegistration.ModifiedBy,
                VacancyType = applicantRegistration.VacancyType,
                MediaVacancyCode = applicantRegistration.MediaVacancyCode,
                VacancyCode = applicantRegistration.VacancyCode,
                NumberOfApplicant = applicantRegistration.NumberOfApplicant,
                JobtitleName = applicantRegistration.JobtitleName,
                IsTransfered = applicantRegistration.IsTransfered,
                BranchId = GetBranch(applicantRegistration.VacancyId)

            });

            return Json(result);
        }
        private VacancyType GetType(string code)
        {
            var vacancy = db.VaccancyPlans.Where(x => x.VaccancyCode == code).FirstOrDefault();
            if (vacancy != null)
            {
                return vacancy.VacancyType;
            }
            else
            {
                return VacancyType.PERMANENT;
            }
        }

        [AuthorizeRoles(HrmConstants.HRRecruitmentUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantRegistration_Create([DataSourceRequest]DataSourceRequest request, ApplicantRegistration applicantRegistration)
        {
            ModelState.Clear();
            string jobTitle = "";
            string vacancyCode = "";
            var mediaVacancyCode = "";

            vacancyCode = db.VaccancyPlans.Find(applicantRegistration.VacancyId)?.VaccancyCode;
            mediaVacancyCode = db.RecruitmentVacancy.FirstOrDefault(x => x.VacancyId == applicantRegistration.VacancyId)?.MediaVacancyCode;

            var vac = db.VaccancyPlans.Find(applicantRegistration.VacancyId);
            if (vac != null)
            {
                var look = db.Lookups.FirstOrDefault(x => x.LookupId == vac.JobTitle);
                if (look != null)
                {
                    jobTitle = look.Description;
                }
            }

            if (ModelState.IsValid)
            {
                var entity = new ApplicantRegistration
                {
                    VacancyId = applicantRegistration.VacancyId,

                    IsTransfered = false,
                    JobtitleName = jobTitle,
                    VacancyCode = vacancyCode,
                    MediaVacancyCode = mediaVacancyCode,
                    OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                    DateCreated = DateTime.Now,
                    LastModified = applicantRegistration.LastModified,
                    CreatedBy = User.Identity.Name,
                    ModifiedBy = applicantRegistration.ModifiedBy,
                    VacancyType = GetType(applicantRegistration.VacancyId.ToString()),

                };

                db.ApplicantRegistration.Add(entity);
                db.SaveChanges();
                applicantRegistration.ApplicantRegistrationId = entity.ApplicantRegistrationId;


            }
            return Json(new[] { applicantRegistration }.ToDataSourceResult(request, ModelState));
        }


        [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRRecruitmentUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantRegistration_Update([DataSourceRequest]DataSourceRequest request, ApplicantRegistration applicantRegistration)
        {
            ModelState.Clear();
            string jobTitle = "";
            string vacancyCode = "";
            var mediaVacancyCode = "";


            vacancyCode = db.VaccancyPlans.Find(applicantRegistration.VacancyId)?.VaccancyCode;
            mediaVacancyCode = db.RecruitmentVacancy.FirstOrDefault(x => x.VacancyId == applicantRegistration.VacancyId)?.MediaVacancyCode;

            var vac = db.VaccancyPlans.Find(applicantRegistration.VacancyId);
            if (vac != null)
            {
                var look = db.Lookups.FirstOrDefault(x => x.LookupId == vac.JobTitle);
                if (look != null)
                {
                    jobTitle = look.Description;
                }

            }

            if (ModelState.IsValid)
            {
                var applicant = db.ApplicantRegistration.Find(applicantRegistration.ApplicantRegistrationId);
                if (applicant != null)
                {
                    applicant.VacancyId = applicantRegistration.VacancyId;
                    applicant.IsTransfered = applicantRegistration.IsTransfered;
                    applicant.JobtitleName = jobTitle;
                    applicant.MediaVacancyCode = mediaVacancyCode;
                    applicant.VacancyCode = vacancyCode;
                    applicant.OrgBranchName = applicantRegistration.OrgBranchName;
                    applicant.DateCreated = applicantRegistration.DateCreated;
                    applicant.LastModified = applicantRegistration.LastModified;
                    applicant.CreatedBy = applicantRegistration.CreatedBy;
                    applicant.ModifiedBy = User.Identity.Name;
                    applicant.VacancyType = applicantRegistration.VacancyType;

                    db.Entry(applicant).State = System.Data.Entity.EntityState.Modified;
                    db.SaveChanges();
                }
               

            }

            return Json(new[] { applicantRegistration }.ToDataSourceResult(request, ModelState));
        }

        [AuthorizeRoles(HrmConstants.HRRecruitmentAdmin, HrmConstants.HRAdmin)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult ApplicantRegistration_Destroy([DataSourceRequest]DataSourceRequest request, ApplicantRegistration applicantRegistration)
        {
            ModelState.Clear();

            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                var registration = db.ApplicantRegistration.Find(applicantRegistration.ApplicantRegistrationId);
                if (registration == null)
                {
                    ModelState.AddModelError("", "Applicant registration not found.");
                    return Json(new[] { applicantRegistration }.ToDataSourceResult(request, ModelState));
                }

                var applicants = db.ApplicantDetails.Where(x => x.ApplicantRegistrationId == registration.ApplicantRegistrationId);
                var applicantIds = applicants.Select(x => x.ApplicantDetailId);
                if (db.ApplicantScreenResults.Any(x => x.VacancyId == registration.VacancyId) ||
                    db.ApplicantScreenings.Any(x => applicantIds.Contains(x.ApplicantDetailId)))
                {
                    ModelState.AddModelError("", "This registration cannot be deleted because applicant results have been recorded.");
                    return Json(new[] { applicantRegistration }.ToDataSourceResult(request, ModelState));
                }

                db.ApplicantDetails.RemoveRange(applicants.ToList());
                db.ApplicantRegistration.Remove(registration);
                db.SaveChanges();
                transaction.Commit();

                applicantRegistration.VacancyId = registration.VacancyId;
            }

            UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name,
                "Deleted vacancy id from applicant registration " + applicantRegistration.VacancyId);

            return Json(new[] { applicantRegistration }.ToDataSourceResult(request, ModelState));
        }

        public ActionResult ImportApplicantsFromExcel([DataSourceRequest]DataSourceRequest request, IEnumerable<HttpPostedFileBase> file, string id)
        {

            if (file != null)
            {
                string fileNamePrefix = DateTime.Now.Year + DateTime.Now.Month + DateTime.Now.Day.ToString() + DateTime.Now.Hour + DateTime.Now.Minute;

                //return new JavaScriptResult() { Script = "alert('" + "Data Copied Successfully!!" + "');" };
                DataSet ds = new DataSet();
                #region import

                foreach (HttpPostedFileBase fileBase in file)
                {
                    var postedFileBase = Request.Files["file"];
                    if (postedFileBase != null)
                    {
                        string fileExtension = Path.GetExtension(postedFileBase.FileName);
                        if (fileExtension == ".xls" || fileExtension == ".xlsx" || fileExtension == ".xlsm")
                        {
                            string fileLocation = Server.MapPath("~/App_Data/Import/") + fileNamePrefix + "-" +
                                                  DateTime.Now.Day.ToString() + "-" + DateTime.Now.Month.ToString() + "-" + DateTime.Now.Year.ToString() + User.Identity.Name + postedFileBase.FileName;
                            //if (System.IO.File.Exists(fileLocation))
                            //{
                            //    System.IO.File.Delete(fileLocation);
                            //}
                            postedFileBase.SaveAs(fileLocation);
                            var excelConnectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + fileLocation +
                                                        ";Extended Properties=\"Excel 12.0;HDR=Yes;IMEX=2\"";

                            if (fileExtension == ".xls")
                            {
                                excelConnectionString = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + fileLocation +
                                                        ";Extended Properties=\"Excel 8.0;HDR=Yes;IMEX=2\"";
                            }
                            //connection String for xlsx file format.
                            else if (fileExtension == ".xlsx")
                            {

                                excelConnectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + fileLocation +
                                                        ";Extended Properties=\"Excel 12.0;HDR=Yes;IMEX=2\"";
                            }
                            else if (fileExtension == ".xlsm")
                            {

                                excelConnectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + fileLocation +
                                                        ";Extended Properties=\"Excel 12.0;HDR=Yes;IMEX=2\"";
                            }
                            //Create Connection to Excel work book and add oledb namespace
                            OleDbConnection excelConnection = new OleDbConnection(excelConnectionString);
                            excelConnection.Open();
                            DataTable dt = new DataTable();

                            dt = excelConnection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                            if (dt == null)
                            {
                                return null;
                            }

                            String[] excelSheets = new String[dt.Rows.Count];
                            int t = 0;
                            //excel data saves in temp file here.
                            foreach (DataRow row in dt.Rows)
                            {
                                excelSheets[t] = row["TABLE_NAME"].ToString();
                                t++;
                            }
                            OleDbConnection excelConnection1 = new OleDbConnection(excelConnectionString);
                            string query = string.Format("Select * from [{0}]", excelSheets[0]);
                            using (OleDbDataAdapter dataAdapter = new OleDbDataAdapter(query, excelConnection1))
                            {
                                dataAdapter.Fill(ds);
                            }

                        }
                    }
                }
                #endregion



                if (ModelState.IsValid)
                {
                    if (ds.Tables[0].Rows.Count > 0)
                    {


                        for (int j = 0; j <= ds.Tables[0].Rows.Count - 1; j++)
                        {
                            int vacancyId = 0;
                            string jobTitle = "";
                            string vacancyCode = ds.Tables[0].Rows[j].ItemArray[7].ToString().Trim().ToLower();
                            var vacancy = db.VaccancyPlans.FirstOrDefault(x => x.VaccancyCode.Trim().ToLower() == vacancyCode);
                            if (vacancy == null)
                            {
                                //   ModelState.AddModelError("", "you should enter correct vacancy code");
                                string message = "you should enter correct vacancy code at line " + j;
                                return new JavaScriptResult() { Script = "alert('" + message + "');" };
                            }
                            else
                            {
                                vacancyId = vacancy.VacancyId;

                                var look = db.Lookups.FirstOrDefault(x => x.LookupId == vacancy.JobTitle);
                                if (look != null)
                                {
                                    jobTitle = look.Description;
                                }


                                var applicantReg = db.ApplicantRegistration.FirstOrDefault(x => x.VacancyId == vacancyId);
                                if (applicantReg == null)
                                {
                                    ApplicantRegistration applicantRegistration = new ApplicantRegistration();

                                    applicantRegistration.VacancyId = vacancyId;
                                    applicantRegistration.IsTransfered = false;
                                    applicantRegistration.JobtitleName = jobTitle;
                                    applicantRegistration.DateCreated = DateTime.Now;
                                    applicantRegistration.LastModified = applicantRegistration.LastModified;
                                    applicantRegistration.CreatedBy = User.Identity.Name;
                                    applicantRegistration.ModifiedBy = User.Identity.Name;
                                    applicantRegistration.VacancyType = vacancy.VacancyType;

                                    db.ApplicantRegistration.Add(applicantRegistration);
                                    //  db.Entry(applicantRegistration).State = EntityState.Modified;
                                    db.SaveChanges();
                                }
                                else
                                {
                                    ApplicantDetail applicantDetail = new ApplicantDetail();
                                    Gender gender = Core.Domain.Common.Gender.MALE;
                                    if (ds.Tables[0].Rows[j].ItemArray[2].ToString().Trim().ToLower() == "female" || ds.Tables[0].Rows[j].ItemArray[2].ToString().Trim().ToLower() == "f")
                                    {
                                        gender = Core.Domain.Common.Gender.FEMALE;
                                    }

                                    applicantDetail.ApplicantRegistrationId = applicantReg.ApplicantRegistrationId;
                                    applicantDetail.ApplicantName = ds.Tables[0].Rows[j].ItemArray[0].ToString().Trim();
                                    applicantDetail.Age = Convert.ToInt32(ds.Tables[0].Rows[j].ItemArray[1].ToString().Trim());
                                    applicantDetail.Sex = gender;
                                    applicantDetail.Address = ds.Tables[0].Rows[j].ItemArray[3].ToString().Trim();
                                    //applicantDetail.Education = ds.Tables[0].Rows[j].ItemArray[4].ToString().Trim();
                                    //applicantDetail.Experiance = Convert.ToDecimal(ds.Tables[0].Rows[j].ItemArray[5].ToString().Trim());
                                    applicantDetail.Training = ds.Tables[0].Rows[j].ItemArray[6].ToString().Trim();
                                    applicantDetail.VacancyCode = vacancy.VaccancyCode;

                                    db.ApplicantDetails.Add(applicantDetail);
                                    db.SaveChanges();
                                }

                            }

                        }
                    }
                }

            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult Excel_Export_Save(string contentType, string base64, string fileName)
        {
            var fileContents = Convert.FromBase64String(base64);
            #region export log
            UserHelper.ExportLog(Request.UserHostAddress, "Excel-Export", "Success", User.Identity.Name, "Exported applicant registration");
            #endregion
            return File(fileContents, contentType, fileName);
        }
        [HttpPost]
        public ActionResult Pdf_Export_Save(string contentType, string base64, string fileName)
        {
            var fileContents = Convert.FromBase64String(base64);
            #region export log
            UserHelper.ExportLog(Request.UserHostAddress, "PDF-Export", "Success", User.Identity.Name, "Exported applicant registration");
            #endregion
            return File(fileContents, contentType, fileName);
        }
        //public bool CheckApplicant(int id)
        //{
        //    IQueryable<ApplicantRegistration> applicantregistration = db.ApplicantRegistration.Where(x => x.ApplicantRegistrationId == id);
        //    decimal screenSum = 0;
        //    var SettingSum = EduField + EduLevel + RelatedExp + RelevantExp + Disabliy + Gender + Profile + Training + Dicipline;

        //    foreach (var a in applicantregistration)
        //    {
        //        db = new ExceedDbContext();
        //        screenSum = 0;
        //        var screen =
        //            db.ApplicantScreenResult.Where(
        //                x => x.ApplicantScreeningId == a.ApplicantRegistrationId && x.ReferenceType == "External")
        //                .ToList();
        //        if (screen != null)
        //        {

        //            screenSum = Convert.ToDecimal(screen.Sum(x => x.CurrentResult));
        //            a.TotalResult = screenSum;
        //            var exam =
        //         db.ApplicantExamResult.Where(
        //             x => x.ApplicantScreeningId == a.ApplicantRegistrationId && x.ReferenceType == "External")
        //             .ToList();
        //            if (exam != null)
        //            {
        //                decimal exmSum = Convert.ToDecimal(exam.Sum(x => x.CurrentResult));
        //            }
        //            if (screenSum >= SettingSum)
        //            {
        //                return true;


        //            }
        //        }

        //    }
        //    return false;


        //}
        [HttpPost, ValidateInput(false)]
        public ActionResult ApplyForVacancy(HttpPostedFileBase file, string idh)
        {
            ModelState.Clear();

            if (ModelState.IsValid)
            {
                int applicantDetailId = int.Parse(idh);

                var applicantDetail = db.ApplicantDetails.FirstOrDefault(x => x.ApplicantDetailId == applicantDetailId);
                if (applicantDetail != null && file != null)
                {
                    #region File Validation
                    // Ensure the file is valid and not empty
                    if (file.ContentLength > 0)
                    {
                        // You can add additional validation if needed, e.g., checking the file size.
                        // Remove the extension restrictions to allow all file types
                    }
                    else
                    {
                        ModelState.AddModelError("", "Uploaded file is empty.");
                        return RedirectToAction("Index");  // Adjust as needed
                    }
                    #endregion

                    #region Upload File
                    try
                    {
                        // Use the file name without extension and add timestamp
                        string fileName = Path.GetFileNameWithoutExtension(file.FileName);
                        string fileExtension = Path.GetExtension(file.FileName);
                        fileName = DateTime.Now.ToString("yyyyMMdd") + "-" + fileName.Trim() + fileExtension;
                        string path = HttpContext.Server.MapPath("~/Content/HRM/Recruitment/ApplicationRegistraion/");
                        // Get Upload path from Web.Config file AppSettings
                        //string uploadPath = ConfigurationManager.AppSettings["UserFilePath"];
                        //if (string.IsNullOrEmpty(uploadPath))
                        //{
                        //    throw new ConfigurationErrorsException("UserFilePath is missing in the configuration.");
                        //}

                        // Combine paths correctly and create directory if needed
                        string filePath = Path.Combine(path, fileName);
                        if (!Directory.Exists(path))
                        {
                            Directory.CreateDirectory(path);
                        }

                        // Save the file to the server
                        file.SaveAs(filePath);

                        // Update applicant details
                        applicantDetail.FilePath = filePath;
                        applicantDetail.FileName = fileName;

                        db.Entry(applicantDetail).State = System.Data.Entity.EntityState.Modified;
                        db.SaveChanges();
                    }
                    catch (Exception ex)
                    {
                        // Log the exception as needed
                        ModelState.AddModelError("", "Error saving the file: " + ex.Message);
                        return RedirectToAction("Index");  // Adjust to handle the error appropriately
                    }
                    #endregion
                }
                else
                {
                    ModelState.AddModelError("", "Invalid applicant details or file not provided.");
                    return RedirectToAction("Index");
                }
            }

            return RedirectToAction("Index");
        }

        //public ActionResult ApplyForVacancy(HttpPostedFileBase file, string idh)
        //{
        //    ModelState.Clear();

        //    if (ModelState.IsValid)
        //    {
        //       int applicantDetailId = int.Parse(idh);

        //        var applicantDetail = db.ApplicantDetails.FirstOrDefault(x=>x.ApplicantDetailId == applicantDetailId);
        //        if (applicantDetail != null) {
        //            #region Upload File

        //            //Use Namespace called :  System.IO  
        //            string FileName = Path.GetFileNameWithoutExtension(file.FileName);

        //            //To Get File Extension  
        //            string FileExtension = Path.GetExtension(file.FileName);

        //            //Add Current Date To Attached File Name  
        //            FileName = DateTime.Now.ToString("yyyyMMdd") + "-" + FileName.Trim() + FileExtension;

        //            //Get Upload path from Web.Config file AppSettings.  
        //            string UploadPath = ConfigurationManager.AppSettings["UserFilePath"].ToString();

        //            //Its Create complete path to store in server.  
        //            var FilePath = UploadPath + FileName;

        //            //To copy and save file into server.  
        //             file.SaveAs(FilePath);
        //            #endregion

        //            #region  Update

        //            applicantDetail.FilePath = FilePath;
        //            applicantDetail.FileName = FileName;

        //            db.Entry(applicantDetail).State = System.Data.Entity.EntityState.Modified;
        //            db.SaveChanges();

        //            #endregion

        //        }

        //    }

        //    return RedirectToAction("Index");
        //}
        private static int ToInt(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return 0;

            // Try parse normally
            if (int.TryParse(input, out var result))
                return result;

            // Remove non-digits and retry
            var digitsOnly = new string(input.Where(char.IsDigit).ToArray());
            return int.TryParse(digitsOnly, out result) ? result : 0;
        }

        private static decimal ToDecimal(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return 0m;

            if (decimal.TryParse(input, out var result))
                return result;

            // Remove everything except digits and decimal point
            var clean = new string(input.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray());

            return decimal.TryParse(clean, out result) ? result : 0m;
        }
        private Gender ParseGender(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return Gender.MALE; // default

            input = input.Trim().ToLower();

            if (input == "m" || input == "male" || input == "1")
                return Gender.MALE;

            if (input == "f" || input == "female" || input == "2")
                return Gender.FEMALE;

            // fallback
            return Gender.MALE;
        }

        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
