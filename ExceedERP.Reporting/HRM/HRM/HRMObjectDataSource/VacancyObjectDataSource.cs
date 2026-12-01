using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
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

                return new VacancyViewModel
            {
                BranchName = branchdic?.Name ?? branchdic?.AmharicName,
                DepartmentName = structuredic?.Name,
                JobtitleName = lookupdic?.Description ?? lookupdic?.DescriptionEng,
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
                JobRequirement = HttpUtility.HtmlDecode(vacancy.JobRequirement),
                Responsibility = HttpUtility.HtmlDecode(vacancy.Responsibility),
                CGPA = vacancy.CGPA,
                IsActive = vacancy.IsActive,
                Isposted = vacancy.Isposted,
                Details = new List<VacancyDetailViewModel>()
                };
            }).ToList();
        }
        public void Dispose()
        {
            db.Dispose();
        }
    }
}
