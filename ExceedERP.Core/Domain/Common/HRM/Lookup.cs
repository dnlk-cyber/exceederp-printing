using System.ComponentModel.DataAnnotations;

namespace ExceedERP.Core.Domain.Common.HRM
{
    public class Lookup : TrackUserOperation
    {
        [Key]
        public int LookupId { get; set; } 
        public string Code { get; set; }
        [Display(Name = "Common_Lookup_Category", ResourceType = typeof(Localization.Resources))]
        public string Category { get; set; }
        public int Index { get; set; }
        [Display(Name = "Common_Lookup_LookupType", ResourceType = typeof(Localization.Resources))]
        public LookUpTypes LookupType { get; set; }
        [Display(Name = "Standard Education Level")]
        public StandardEducationLevel? StandardEducationLevel { get; set; }
        [Display(Name = "HR_PerformanceManagment_EmployeePerformance_EvaluationType", ResourceType = typeof(Localization.Resources))]
        public EvaluationType EvalutionType { get; set; }
        [Display(Name = "Common_Lookup_Description", ResourceType = typeof(Localization.Resources))]
        public string Description { get; set; }
        [Display(Name = "Common_Lookup_Description_Eng", ResourceType = typeof(Localization.Resources))]
        public string DescriptionEng { get; set; }
        public bool IsDefault { get; set; }
        [Display(Name = "Common_PersonEmployee_IsActive", ResourceType = typeof(Localization.Resources))]
        public bool IsActive { get; set; }
        [Display(Name = "HR_Company_JobTitleMapping_MainFunction", ResourceType = typeof(Localization.Resources))]
        public string MainFunction { get; set; }
        [Display(Name = "Common_Lookup_Description_Eng_Information_one", ResourceType = typeof(Localization.Resources))]
        public string InformationOne { get; set; }
        [Display(Name = "Common_Lookup_Description_Eng_Information_Two", ResourceType = typeof(Localization.Resources))]
        public string InformationTwo { get; set; }
        [Range(0, int.MaxValue, ErrorMessage = "Please enter valid integer Number")]
        [Display(Name = "HR_Allowance_AllowanceTypeRule_TaxTrasholdAmount", ResourceType = typeof(Localization.Resources))]
        public decimal TaxTresholdAmount { get; set; }
        [Display(Name = "HR_Allowance_AllowanceTypeRule_Percentage", ResourceType = typeof(Localization.Resources))]
        [Range(0, 100, ErrorMessage = "Please enter valid integer Number")]
        public decimal Percentage { get; set; }
        [Display(Name = "Remark", ResourceType = typeof(Localization.Resources))]

        public string Remark { get; set; }
    }

    public enum StandardEducationLevel
    {
        No_Formal_Education = 1,
        Literacy_or_Adult_Education = 2,
        Primary_Education = 3,
        Lower_Secondary = 4,
        Upper_Secondary = 5,
        Grade_12 = 6,
        Certificate = 7,
        TVET_Level_1 = 8,
        TVET_Level_2 = 9,
        TVET_Level_3 = 10,
        TVET_Level_4 = 11,
        TVET_Level_5 = 12,
        Diploma = 13,
        Advanced_Diploma = 14,
        Associate_Degree = 15,
        Bachelors_Degree = 16,
        Postgraduate_Certificate = 17,
        Postgraduate_Diploma = 18,
        Masters_Degree = 19,
        Doctorate = 20,
        Other = 21
    }
}
