using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.OleDb;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using ExceedERP.Core.Domain.Common;
using ExceedERP.Core.Domain.Common.HRM;
using ExceedERP.Core.Domain.HRM.SalaryStructure;
using ExceedERP.DataAccess.Context;
using ExceedERP.Web.Controllers;
using ExceedERP.Helpers.Common;
using ExceedERP.Web.Areas.HRM.Controllers;
using ExceedERP.Web.Helpers;
using ExceedERP.Core.Domain.Global;

namespace ExceedERP.Web.Areas.Common.Controllers
{
    [AuthorizeRoles(HR_Admin)]
    public class LookupsController : BaseController
    {
        private ExceedDbContext db = new ExceedDbContext();
        private const string HR_Admin = "HR_Admin";
        [AuthorizeRoles(HR_Admin)]
        public ActionResult Index()
        {
            SetValues();
            return View();
        }
        private void SetValues()
        {
            var LookUpTypes = Enum.GetValues(typeof(LookUpTypes))
                      .Cast<LookUpTypes>()
                      .ToList();
            var LookUpList = LookUpTypes.Select(s => new { Text = s.ToString(), Value = s.ToString() });
            ViewData["LookUpTypes"] = LookUpList;
            ViewData["StandardEducationLevels"] = Enum.GetValues(typeof(StandardEducationLevel))
                .Cast<StandardEducationLevel>()
                .Select(level => new { Value = (int)level, Text = level.ToString().Replace('_', ' ') })
                .ToList();
        }
        public ActionResult Lookups_Read([DataSourceRequest]DataSourceRequest request)
        {
            IQueryable<Lookup> lookups = db.Lookups.OrderBy(l => l.LookupType);
            DataSourceResult result = lookups.ToDataSourceResult(request, lookup => new
            {
                LookupId = lookup.LookupId,
                Code = lookup.Code,
                Category = lookup.Category,
                Index = lookup.Index,
                LookupType = lookup.LookupType,
                StandardEducationLevel = lookup.StandardEducationLevel,
                EvalutionType = lookup.EvalutionType,
                Percentage = lookup.Percentage,
                Description = lookup.Description,
                IsDefault = lookup.IsDefault,
                IsActive = lookup.IsActive,
                DescriptionEng = lookup.DescriptionEng,
                MainFunction = lookup.MainFunction,
                InformationOne = lookup.InformationOne,
                InformationTwo = lookup.InformationTwo,
                TaxTresholdAmount = lookup.TaxTresholdAmount,
                Remark = lookup.Remark
            });

            return Json(result);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult Lookups_Create([DataSourceRequest]DataSourceRequest request, Lookup lookup)
        {
            ValidateEducationLevel(lookup);

            using (var transaction = db.Database.BeginTransaction())
            {
                if (!LockLookupNames(lookup.LookupType) || !ValidateLookupNames(lookup) ||
                    !ValidateEducationLevelIndex(lookup) || !ModelState.IsValid)
                    return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));

                lookup.DateCreated = DateTime.Now;
                lookup.CreatedBy = User.Identity.Name;
                lookup.IsDefault = true;
                lookup.IsActive = true;
                var entity = GetMappedObject(lookup);
                db.Lookups.Add(entity);
                db.SaveChanges();
                transaction.Commit();
                lookup.LookupId = entity.LookupId;
            }

            CacheHelper.InvalidateJobTitlesCache();
            return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult Lookups_Update([DataSourceRequest]DataSourceRequest request, Lookup lookup)
        {
            ValidateEducationLevel(lookup);

            using (var transaction = db.Database.BeginTransaction())
            {
                if (!LockLookupNames(lookup.LookupType))
                    return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));

                var existing = db.Lookups.AsNoTracking().FirstOrDefault(x => x.LookupId == lookup.LookupId);
                if (!ValidateLookupNames(lookup, existing) || !ValidateEducationLevelIndex(lookup, existing) || !ModelState.IsValid)
                    return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));

                lookup.LastModified = DateTime.Now;
                lookup.ModifiedBy = User.Identity.Name;
                var entity = GetMappedObject(lookup);
                db.Entry(entity).State = EntityState.Modified;
                db.SaveChanges();
                transaction.Commit();
            }

            return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));
        }

        private bool LockLookupNames(LookUpTypes lookupType)
        {
            // Hold the lock through SaveChanges so concurrent requests cannot both pass validation.
            var result = db.Database.SqlQuery<int>(@"
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock
                    @Resource = @p0, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;
                SELECT @result;", "Common.Lookup.Names." + (int)lookupType).Single();

            if (result >= 0)
                return true;

            ModelState.AddModelError("", "Another lookup is being saved. Please try again.");
            return false;
        }

        private bool ValidateLookupNames(Lookup lookup, Lookup existing = null)
        {
            var description = lookup.Description?.Trim();
            if (string.IsNullOrEmpty(description))
            {
                ModelState.AddModelError(nameof(Lookup.Description), "Description is required.");
                return false;
            }

            var englishName = lookup.DescriptionEng?.Trim();
            var sameType = existing != null && existing.LookupType == lookup.LookupType;
            var checkDescription = !sameType || !LookupNamesEqual(existing.Description, description);
            var checkEnglishName = !string.IsNullOrEmpty(englishName) &&
                (!sameType || !LookupNamesEqual(existing.DescriptionEng, englishName));
            if (!checkDescription && !checkEnglishName)
                return true;

            var lookupsOfType = db.Lookups.Where(x => x.LookupType == lookup.LookupType);
            if (existing != null)
                lookupsOfType = lookupsOfType.Where(x => x.LookupId != existing.LookupId);

            var existingNames = lookupsOfType
                .Select(x => new { x.Description, x.DescriptionEng })
                .ToList();

            var duplicateDescription = checkDescription && existingNames.Any(x => LookupNamesEqual(x.Description, description));
            var duplicateEnglishName = checkEnglishName && existingNames.Any(x => LookupNamesEqual(x.DescriptionEng, englishName));

            if (duplicateDescription)
                ModelState.AddModelError(nameof(Lookup.Description), "A lookup with this description already exists for this type.");
            if (duplicateEnglishName)
                ModelState.AddModelError(nameof(Lookup.DescriptionEng), "A lookup with this English name already exists for this type.");

            return !duplicateDescription && !duplicateEnglishName;
        }

        private static bool LookupNamesEqual(string first, string second)
        {
            return string.Equals(first?.Trim(), second?.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private bool ValidateEducationLevelIndex(Lookup lookup, Lookup existing = null)
        {
            if (lookup.LookupType != LookUpTypes.EDUCATION_LEVEL)
                return true;

            if (existing != null && existing.LookupType == lookup.LookupType && existing.Index == lookup.Index)
                return true;

            var conflictingLookups = db.Lookups.Count(x => x.LookupType == lookup.LookupType && x.Index == lookup.Index);
            if (conflictingLookups <= 2)
                return true;

            ModelState.AddModelError(nameof(Lookup.Index), "This index is already used by three education levels. Higher indexes represent higher education levels.");
            return false;
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult Lookups_Destroy([DataSourceRequest]DataSourceRequest request, Lookup lookup)
        {
            if (!ModelState.IsValid)
                return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));

            Lookup entity;
            using (var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable))
            {
                entity = db.Lookups.Find(lookup.LookupId);
                if (entity == null)
                {
                    ModelState.AddModelError("", "This lookup no longer exists.");
                    return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));
                }

                var referencingTable = FindLookupReference(entity.LookupId);
                if (referencingTable != null)
                {
                    ModelState.AddModelError("", "This lookup cannot be deleted because it is used in " + referencingTable + ".");
                    return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));
                }

                db.Lookups.Remove(entity);
                db.SaveChanges();
                transaction.Commit();
            }

            UserHelper.DeleteLog(Request.UserHostAddress, "Delete", "Success", User.Identity.Name,
                "Deleted Lookup " + entity.LookupType + " " + entity.Description);
            CacheHelper.InvalidateJobTitlesCache();
            return Json(new[] { lookup }.ToDataSourceResult(request, ModelState));
        }

        private string FindLookupReference(int lookupId)
        {
            // Include declared foreign keys (even cascading ones) and legacy lookup IDs
            // that are stored without a foreign-key constraint.
            return db.Database.SqlQuery<string>(@"
                DECLARE @lookupTable int = OBJECT_ID(N'[Common].[Lookup]', N'U');
                IF @lookupTable IS NULL
                    THROW 50001, 'The lookup table could not be resolved.', 1;

                DECLARE @table nvarchar(517), @column nvarchar(258), @sql nvarchar(max), @used bit = 0;
                DECLARE reference_columns CURSOR LOCAL FAST_FORWARD FOR
                    SELECT QUOTENAME(s.name) + N'.' + QUOTENAME(t.name),
                        CASE WHEN TYPE_NAME(c.system_type_id) IN (N'varchar', N'nvarchar', N'char', N'nchar')
                            THEN N'TRY_CONVERT(int, ' + QUOTENAME(c.name) + N')'
                            ELSE QUOTENAME(c.name) END
                    FROM sys.tables t
                    JOIN sys.schemas s ON s.schema_id = t.schema_id
                    JOIN sys.columns c ON c.object_id = t.object_id
                    WHERE t.object_id <> @lookupTable
                      AND (
                        EXISTS (
                            SELECT 1 FROM sys.foreign_key_columns fk
                            WHERE fk.parent_object_id = c.object_id AND fk.parent_column_id = c.column_id
                              AND fk.referenced_object_id = @lookupTable
                              AND fk.referenced_column_id = COLUMNPROPERTY(@lookupTable, N'LookupId', 'ColumnId')
                        )
                        OR (
                            TYPE_NAME(c.system_type_id) IN (N'tinyint', N'smallint', N'int', N'bigint')
                            AND NOT EXISTS (
                                SELECT 1 FROM sys.foreign_key_columns fk
                                WHERE fk.parent_object_id = c.object_id AND fk.parent_column_id = c.column_id
                            )
                            AND (
                                c.name LIKE N'%LookupId' OR c.name = N'LookUpId'
                                OR (s.name IN (N'HRM', N'EXCEED', N'Education') AND c.name IN (
                                    N'EduLevel', N'EduField', N'EducationLevelId', N'EducationFieldId',
                                    N'AppliedEducationLevelId', N'AppliedEducationFieldId',
                                    N'EducationLevelSettingId', N'EducationFieldSettingId',
                                    N'RelatedEducationLevelId', N'RelevantEducationLevelId'
                                ))
                                OR (s.name = N'Education' AND t.name = N'EducationFiledMapping'
                                    AND c.name IN (N'RelatedFieldId', N'RelevantFieldId'))
                                OR (s.name = N'HRM' AND t.name = N'Trainee' AND c.name = N'EducationLevel')
                                OR (s.name = N'HRM' AND t.name = N'Vacancy' AND c.name = N'JobTitle')
                                OR (s.name = N'HRM' AND t.name = N'TrainingPlan' AND c.name = N'Course')
                                OR (s.name = N'HRM' AND t.name = N'JobTitleMappingTemp' AND c.name = N'ProjectType')
                                OR (s.name = N'HRM' AND t.name IN (N'NeedAssessment', N'NeedAssessmentSummary', N'TrainingNeedRequests')
                                    AND c.name = N'RequiredTraining')
                                OR (s.name = N'HRM' AND t.name IN (N'OtherBenefits', N'EmployeeBenefitDetails')
                                    AND c.name IN (N'BenefitName', N'UnitofMeasurement'))
                                OR (s.name = N'HRM' AND t.name = N'Probation' AND c.name = N'Decision')
                                OR (s.name = N'EXCEED' AND t.name IN (N'ScreeningExperienceJobtitle', N'ScreeningExperienceJobtitleForInternal')
                                    AND c.name = N'ExperienceJobTitleId')
                                OR (s.name IN (N'HRM', N'Performance', N'Payroll', N'Insurance')
                                    AND c.name IN (N'JobTitleId', N'JobtitleId'))
                            )
                        )
                        OR (s.name = N'HRM' AND t.name = N'Employee' AND c.name = N'Nation')
                        OR (s.name = N'HRM' AND t.name IN (N'NeedAssessment', N'NeedAssessmentSummary') AND c.name = N'Type')
                        OR (s.name = N'Global' AND t.name = N'AssignApprovalGroup' AND c.name = N'Job')
                      )
                    ORDER BY s.name, t.name, c.name;

                OPEN reference_columns;
                FETCH NEXT FROM reference_columns INTO @table, @column;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    SET @sql = N'SET @used = CASE WHEN EXISTS (SELECT 1 FROM ' + @table
                        + N' WHERE ' + @column + N' = @id) THEN 1 ELSE 0 END;';
                    EXEC sys.sp_executesql @sql, N'@id int, @used bit OUTPUT', @id = @p0, @used = @used OUTPUT;
                    IF @used = 1 BREAK;
                    FETCH NEXT FROM reference_columns INTO @table, @column;
                END;
                CLOSE reference_columns;
                DEALLOCATE reference_columns;

                SELECT @table WHERE @used = 1;", lookupId).SingleOrDefault();
        }

        private Lookup GetMappedObject(Lookup lookup)
        {
            var entity = new Lookup
            {
                LookupId = lookup.LookupId,
                Code = lookup.Code,
                Category = lookup.Category,
                Index = lookup.Index,
                LookupType = lookup.LookupType,
                StandardEducationLevel = lookup.StandardEducationLevel,
                EvalutionType = lookup.EvalutionType,
                Description = lookup.Description,
                Percentage = lookup.Percentage,
                DescriptionEng = lookup.DescriptionEng,
                IsDefault = lookup.IsDefault,
                IsActive = lookup.IsActive,
                MainFunction = lookup.MainFunction,
                InformationOne = lookup.InformationOne,
                InformationTwo = lookup.InformationTwo,
                TaxTresholdAmount = lookup.TaxTresholdAmount,
                CreatedBy = lookup.CreatedBy,
                DateCreated = lookup.DateCreated,
                LastModified = lookup.LastModified,
                ModifiedBy = lookup.ModifiedBy,
                OrgBranchName = lookup.OrgBranchName,
                Remark = lookup.Remark
            };
            return entity;
        }

        private void ValidateEducationLevel(Lookup lookup)
        {
            if (lookup.LookupType != LookUpTypes.EDUCATION_LEVEL)
                lookup.StandardEducationLevel = null;
            else if (lookup.StandardEducationLevel.HasValue &&
                !Enum.IsDefined(typeof(StandardEducationLevel), lookup.StandardEducationLevel.Value))
                ModelState.AddModelError(nameof(Lookup.StandardEducationLevel), "Select a valid standard education level.");
        }

        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult EnableOrDisable(int id)
        {
            var lookup = db.Lookups.Find(id);

            if (lookup == null)
            {
                // Record not found response
                return Json(new
                {
                    Message = "Record Not Found.",
                    Status = "not_ok"
                }, JsonRequestBehavior.AllowGet);
            }

            // Toggle IsActive status
            bool isCurrentlyActive = lookup.IsActive;
            lookup.IsActive = !isCurrentlyActive;
            db.Entry(lookup).State = EntityState.Modified;
            db.SaveChanges();

            #region Operation Log

            var empId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
            string logMessage = $"{User.Identity.Name} {(isCurrentlyActive ? "Disabled" : "Enabled")} lookup '{lookup.Description}' (IsActive: {lookup.IsActive}).";

            if (empId != 0)
            {
                var employee = db.Person_Employee.Find(empId);
                if (employee != null)
                {
                    logMessage = $"{employee.FullNameaEnglish} {logMessage}";
                }
            }

            UserHelper.OperationLog(Request.UserHostAddress, "Lookup Management", "Success", User.Identity.Name, logMessage, Modules.Common);

            #endregion

            // Success response
            return Json(new
            {
                Message = $"You successfully {(isCurrentlyActive ? "Disabled" : "Enabled")} this Lookup.",
                Status = "OK"
            }, JsonRequestBehavior.AllowGet);
        }

        //public ActionResult EnableOrDisable(int id)
        //{
        //    var lookup = db.Lookups.Find(id);

        //    if (lookup != null && lookup.IsActive)
        //    {

        //        lookup.IsActive = false;

        //        db.Entry(lookup).State = EntityState.Modified;
        //        db.SaveChanges();

        //        #region operation log

        //        var empId = UserInformationHelper.GetEmployeeId(User.Identity.Name);
        //        if (empId != 0)
        //        {
        //            var employee = db.Person_Employee.Find(empId);
        //            if (employee != null)
        //            {
        //                UserHelper.OperationLog(Request.UserHostAddress, "Company Structure ", "Success", User.Identity.Name, employee.FullNameaEnglish + " Add new comopany Sturucture " + jobTitle.Lookup.Description + "IsActive" + jobTitle.IsActive, Modules.HRM);

        //            }
        //        }
        //        else
        //        {
        //            UserHelper.OperationLog(Request.UserHostAddress, "Company Structure ", "Success", User.Identity.Name, User.Identity.Name + " Add new comopany Sturucture " + jobTitle.Lookup.Description + "IsActive" + jobTitle.IsActive, Modules.HRM);

        //        }


        //        #endregion
        //        var formattedData = new
        //        {
        //            Message = "You successfully Disabled this Job Title.",
        //            Status = "OK"
        //        };
        //        return Json(formattedData, JsonRequestBehavior.AllowGet);
        //    }
        //    if (lookup != null && lookup.IsActive == false)
        //    {

        //        lookup.IsActive = true;

        //        //db.JobTitleMapping.Attach(jobTitle);
        //        db.Entry(lookup).State = EntityState.Modified;
        //        db.SaveChanges();
        //        #region operation log

        //        var empId = UserInformationHelper.GetEmployeeId(User.Identity.Name);

        //        if (empId != 0)
        //        {
        //            var employee = db.Person_Employee.Find(empId);
        //            if (employee != null)
        //            {
        //                UserHelper.OperationLog(Request.UserHostAddress, "Kook Up ", "Success", User.Identity.Name, employee.FullNameaEnglish + " Add new Look " + jobTitle.Lookup.Description + "IsActive" + jobTitle.IsActive, Modules.Common);

        //            }
        //        }
        //        else
        //        {
        //            UserHelper.OperationLog(Request.UserHostAddress, "Look Up ", "Success", User.Identity.Name, User.Identity.Name + " Add new Look " + jobTitle.Lookup.Description + "IsActive" + jobTitle.IsActive, Modules.Common);

        //        }

        //        #endregion

        //        var formattedData = new
        //        {
        //            Message = "You successfully enabled .",
        //            Status = "OK"
        //        };
        //        return Json(formattedData, JsonRequestBehavior.AllowGet);
        //    }
        //    var formattedData1 = new
        //    {
        //        Message = "Record Not Found .",
        //        Status = "FAIL"
        //    };
        //    return Json(formattedData1, JsonRequestBehavior.AllowGet);

        //}

        public ActionResult DownloadTemplate(string filename)
        {


            db = new ExceedDbContext();
            try
            {

                WebClient req = new WebClient();
                HttpResponse response = System.Web.HttpContext.Current.Response;
                response.Clear();
                response.ClearContent();
                response.ClearHeaders();
                response.Buffer = true;
                response.AddHeader("Content-Disposition",
                    "attachment;filename=\"" + filename + "\"");
                byte[] datas = req.DownloadData(Server.MapPath("~/Content/Template/HRM/" + filename));
                response.BinaryWrite(datas);
                response.End();
                HRMInputs.SelectedFile = 0;
                return File(filename, "application/vnd.ms-excel");// attachment.FileType);
            }

            catch (Exception)
            {

                // throw;
            }
            HRMInputs.SelectedFile = 0;
            return null;
        }
        [HttpPost]
        public ActionResult Excel_Export_Save(string contentType, string base64, string fileName)
        {
            var fileContents = Convert.FromBase64String(base64);
            #region export log
            UserHelper.ExportLog(Request.UserHostAddress, "Excel-Export", "Success", User.Identity.Name, "Exported Lookup");
            #endregion
            return File(fileContents, contentType, fileName);
        }
        [HttpPost]
        public ActionResult Pdf_Export_Save(string contentType, string base64, string fileName)
        {
            var fileContents = Convert.FromBase64String(base64);
            #region export log
            UserHelper.ExportLog(Request.UserHostAddress, "PDF-Export", "Success", User.Identity.Name, "Exported Lookup");
            #endregion
            return File(fileContents, contentType, fileName);
        }
        public ActionResult Lookup_Import([DataSourceRequest] DataSourceRequest request,
          IEnumerable<HttpPostedFileBase> file)
        {
            #region Import

            string addtionalName = DateTime.Now.Year.ToString() +
                DateTime.Now.Month.ToString() + DateTime.Now.Day.ToString() +
                DateTime.Now.Hour.ToString() + DateTime.Now.Minute.ToString() +
                DateTime.Now.Second.ToString();
            System.Data.DataSet ds = new System.Data.DataSet();
            Step issuee = db.Steps.FirstOrDefault();
            List<Step> issues = new List<Step>();
            foreach (HttpPostedFileBase fileBase in file)
            {
                string fileExtension = System.IO.Path.GetExtension(Request.Files["file"].FileName);
                if (fileExtension == ".xls" || fileExtension == ".xlsx" || fileExtension == ".xlsm")
                {
                    string fileLocation = Server.MapPath("~/Content/Import/HRM/") + addtionalName + Request.Files["file"].FileName;
                    if (System.IO.File.Exists(fileLocation))
                    {
                        System.IO.File.Delete(fileLocation);
                    }
                    Request.Files["file"].SaveAs(fileLocation);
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
                    System.Data.DataTable dt = new System.Data.DataTable();

                    dt = excelConnection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                    if (dt == null)
                    {
                        return null;
                    }

                    String[] excelSheets = new String[dt.Rows.Count];
                    int t = 0;
                    //excel data saves in temp file here.
                    foreach (System.Data.DataRow row in dt.Rows)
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
            var lookUpTypes = Enum.GetValues(typeof(LookUpTypes))
               .Cast<LookUpTypes>()
               .ToList();
            List<Lookup> issueImports = new List<Lookup>();
            if (ds.Tables[0].Rows.Count > 0)
            {
                for (int j = 0; j <= ds.Tables[0].Rows.Count - 1; j++)
                {
                    Lookup import = new Lookup
                    {
                        Description = ds.Tables[0].Rows[j].ItemArray[0].ToString(),
                        LookupType = lookUpTypes.Where(x => x.ToString() == (ds.Tables[0].Rows[j].ItemArray[1].ToString()).Trim()).FirstOrDefault(),
                        Remark = ds.Tables[0].Rows[j].ItemArray[2].ToString(),

                    };

                    issueImports.Add(import);

                }
            }
            foreach (var lookup in issueImports)
            {
                if (string.IsNullOrWhiteSpace(lookup.Description))
                    continue;

                using (var transaction = db.Database.BeginTransaction())
                {
                    if (!LockLookupNames(lookup.LookupType) || !ValidateLookupNames(lookup))
                        continue;

                    var entity = new Lookup
                    {
                        Description = lookup.Description,
                        Remark = lookup.Remark,
                        Category = lookup.Category,
                        Index = lookup.Index,
                        IsDefault = lookup.IsDefault,
                        IsActive = true,
                        LookupType = lookup.LookupType,
                        DateCreated = DateTime.Now,
                        LastModified = lookup.LastModified,
                        CreatedBy = User.Identity.Name,
                        ModifiedBy = lookup.ModifiedBy,
                        OrgBranchName = UserInformationHelper.GetUserDefaultBranch(User.Identity.Name),
                    };

                    db.Lookups.Add(entity);
                    db.SaveChanges();
                    transaction.Commit();
                    lookup.LookupId = entity.LookupId;
                }
            }

            #endregion




            return Json(new[] { issuee }.ToDataSourceResult(request, ModelState));

        }
        protected override void Dispose(bool disposing)
        {
            db.Dispose();
            base.Dispose(disposing);
        }
    }
}
