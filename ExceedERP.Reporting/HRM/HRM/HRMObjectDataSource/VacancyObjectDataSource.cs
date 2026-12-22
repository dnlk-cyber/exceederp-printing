using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Text.RegularExpressions;
using System.Xml;
using ExceedERP.Core.Domain.Common;
using ExceedERP.DataAccess.Context;
using ExceedERP.Reporting.HRM.HRM.HRMViewModel;

namespace ExceedERP.Reporting.HRM.HRM.HRMObjectDataSource
{

    [DataObject]
    public class VacancyObjectDataSource : IDisposable
    {
        private ExceedDbContext db = new ExceedDbContext();
        [DataObjectMethod(DataObjectMethodType.Select)]
        public List<VacancyViewModel> GetVacancies(string vacancyId)
        {
            var ids = (vacancyId ?? "").Split(',')
                .Select(value => int.TryParse(value, out var id) ? id : 0)
                .Where(id => id > 0).Distinct().ToList();
            var vacancies = db.VaccancyPlans.Where(x => ids.Contains(x.VacancyId)).ToList();
            var jobTitleIds = vacancies.Select(x => x.JobTitle).Distinct().ToList();
            var vacancyDetails = db.VacancyDetails.Where(x => ids.Contains(x.VacancyId))
                .OrderBy(x => x.VacancyDetailId).ToList().ToLookup(x => x.VacancyId);
            var educationDetails = db.EducationLevelDetails
                .Where(x => jobTitleIds.Contains(x.ExperienceJob.LookupId))
                .OrderByDescending(x => x.EducationLevelDetailId)
                .Select(x => new { JobTitleId = x.ExperienceJob.LookupId, x.LookupId, x.Experience, x.Remark })
                .ToList().ToLookup(x => x.JobTitleId);
            var mediaCodes = db.RecruitmentVacancy.Where(x => ids.Contains(x.VacancyId)).ToList()
                .ToLookup(x => x.VacancyId, x => x.MediaVacancyCode);

            var structure = db.MainCompanyStructures.ToDictionary(x => x.OrgStructureId);
            var lookups = db.Lookups.ToDictionary(x => x.LookupId);
            var branch = db.Branch.ToDictionary(x => x.BranchId);
            bool datePreference = db.DatePreferenceSettings.FirstOrDefault()?.UseEthiopianDate ?? true;

            return vacancies.OrderBy(x => ids.IndexOf(x.VacancyId)).Select(vacancy =>
            {
                branch.TryGetValue(vacancy.BranchId, out var branchdic);
                structure.TryGetValue(vacancy.Department ?? 0, out var structuredic);
                lookups.TryGetValue(vacancy.JobTitle, out var lookupdic);
                var jobTitle = lookupdic?.Description ?? lookupdic?.DescriptionEng;

                var details = vacancyDetails[vacancy.VacancyId].Select(detail =>
                {
                    lookups.TryGetValue(detail.LookupId, out var educationLevel);
                    return new VacancyDetailViewModel
                    {
                        JobTitle = jobTitle,
                        Experience = detail.Experience,
                        Description = FormatRequirementDescription(educationLevel?.Description, detail.Decription)
                    };
                }).ToList();

                if (details.Count == 0)
                {
                    details = educationDetails[vacancy.JobTitle].Select(detail =>
                    {
                        lookups.TryGetValue(detail.LookupId, out var educationLevel);
                        return new VacancyDetailViewModel
                        {
                            JobTitle = jobTitle,
                            Experience = detail.Experience,
                            Description = FormatRequirementDescription(educationLevel?.Description, detail.Remark)
                        };
                    }).ToList();
                }

                return new VacancyViewModel
            {
                BranchName = branchdic?.Name ?? branchdic?.AmharicName,
                DepartmentName = structuredic?.Name,
                JobtitleName = jobTitle,
                VaccancyCode = vacancy.VaccancyCode,
                VacancyMediaCode = mediaCodes[vacancy.VacancyId].FirstOrDefault(),
                From = datePreference ? vacancy.FromVacAm : vacancy.From.ToString("dd.MM.yyyy"),
                To = datePreference ? vacancy.ToVacAm : vacancy.To.ToString("dd.MM.yyyy"),
                TotalYearOfExperience = vacancy.TotalYearOfExperience,
                VacancyType = vacancy.VacancyType.ToString(),
                RecruSource = vacancy.RecruSource.ToString(),
                ExperienceLevel = vacancy.ExperienceLevel.ToString(),
                EthioJobsCode = vacancy.EthioJobsCode,
                LocationName = vacancy.Location,
                Salary = vacancy.Salary,
                NoOfVacant = vacancy.NoOfVacant,
                JobRequirement = NormalizeReportHtml(vacancy.JobRequirement),
                Responsibility = NormalizeReportHtml(vacancy.Responsibility),
                CGPA = vacancy.CGPA,
                IsActive = vacancy.IsActive,
                Isposted = vacancy.Isposted,
                Details = details
                };
            }).ToList();
        }

        private static string FormatRequirementDescription(string educationLevel, string description)
        {
            return string.Join(" - ", new[] { educationLevel, description }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
        }

        internal static string NormalizeReportHtml(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            // Kendo stores editor HTML encoded. Decode the outer layer only.
            var html = Regex.IsMatch(value, @"<\s*/?\s*[a-z]", RegexOptions.IgnoreCase)
                ? value
                : HttpUtility.HtmlDecode(value);

            html = Regex.Replace(html, @"<br\s*/?>", "<br/>", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<(/?)strong(?:\s[^>]*)?>", "<$1b>", RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<(/?)em(?:\s[^>]*)?>", "<$1i>", RegexOptions.IgnoreCase);
            // HtmlTextBox parses XML, so only XML entities and properly escaped ampersands are valid.
            html = Regex.Replace(html, @"&(?:#(?:[xX][0-9a-fA-F]+|\d+)|[a-zA-Z][a-zA-Z0-9]*);|&",
                match => HttpUtility.HtmlEncode(HttpUtility.HtmlDecode(match.Value)));
            html = html.Replace("&nbsp;", "&#160;");

            try
            {
                var document = new XmlDocument { XmlResolver = null };
                document.LoadXml("<root>" + html + "</root>");
                return html;
            }
            catch (XmlException)
            {
                // Preserve readable text and paragraph/list breaks in older malformed editor content.
                var plain = Regex.Replace(html, @"<li\b[^>]*>", "• ", RegexOptions.IgnoreCase);
                plain = Regex.Replace(plain, @"<br\s*/?>|</(?:p|div|li|tr)>", "\n", RegexOptions.IgnoreCase);
                plain = HttpUtility.HtmlDecode(Regex.Replace(plain, @"</?[a-z][^>]*>", "", RegexOptions.IgnoreCase));
                return HttpUtility.HtmlEncode(plain).Replace("&nbsp;", "&#160;")
                    .Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br/>");
            }
        }

        public void Dispose()
        {
            db.Dispose();
        }
    }
}
