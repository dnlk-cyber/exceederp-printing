using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ExceedERP.Core.Domain.Global;
using ExceedERP.Core.Domain.Procurement.Settings;
using ExceedERP.Core.Domain.Procurement.Tender;
using ExceedERP.DataAccess.Context;
using ExceedERP.Helpers.Common;
using ExceedERP.Web.Helpers;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;

namespace ExceedERP.Web.Areas.Procurement.Controllers.Bid
{
    public class TenderMessageController : Controller
    {
        private readonly ExceedDbContext _db = new ExceedDbContext();

        [AuthorizeRoles(ProcurementRoles.ProcurementTenderUser, ProcurementRoles.ProcurementTenderApprover)]
        public ActionResult Index()
        {
            return View();
        }

        private static string _filePath;
        private static string _uploadedFileName;

        public void UploadDocument([DataSourceRequest]DataSourceRequest request, IEnumerable<HttpPostedFileBase> tenderdocument, string id)
        {
            int tendId = int.Parse(id);
            if (tenderdocument != null)
            {

                string subPath = "~/App_Data/Uploads/Procurement/TenderMessages/" + "Tender" + id.ToString();

                bool exists = Directory.Exists(Server.MapPath(subPath));

                if (!exists)
                    Directory.CreateDirectory(Server.MapPath(subPath));

                foreach (var file in tenderdocument)
                {
                    string fileName = Path.GetFileName(file.FileName);
                    string physicalPath = Server.MapPath(subPath + "/" + fileName);
                    _uploadedFileName = fileName;
                    file.SaveAs(physicalPath);
                    _filePath = physicalPath;

                }


            }
        }

        [AuthorizeRoles(ProcurementRoles.ProcurementTenderUser, ProcurementRoles.ProcurementTenderApprover)]
        public ActionResult TenderMessages_Read([DataSourceRequest]DataSourceRequest request, int? id)
        {
            var tendermessages = _db.TenderMessages.AsQueryable();
            if (id.HasValue && id.Value > 0)
            {
                tendermessages = tendermessages.Where(x => x.TenderId == id.Value);
            }

            var messages = tendermessages.ToList();
            var employeeIds = messages
                .Select(x => ParseId(x.Receiver))
                .Where(x => x > 0)
                .Distinct()
                .ToList();
            var departmentIds = messages
                .Select(x => ParseId(x.ReceiverDepartment))
                .Where(x => x > 0)
                .Distinct()
                .ToList();

            var employees = _db.Person_Employee
                .Where(x => employeeIds.Contains(x.EmployeeId))
                .ToList()
                .ToDictionary(x => x.EmployeeId);
            var departments = _db.MainCompanyStructures
                .Where(x => departmentIds.Contains(x.OrgStructureId))
                .ToDictionary(x => x.OrgStructureId, x => x.Name);

            DataSourceResult result = messages.ToDataSourceResult(request, tenderMessages => new
            {
                TenderMessagesId = tenderMessages.TenderMessagesId,
                TenderId = tenderMessages.TenderId,
                Sender = tenderMessages.Sender,
                Receiver = tenderMessages.Receiver,
                ReceiverName = EmployeeName(employees, tenderMessages.Receiver),
                ReceiverDepartment = tenderMessages.ReceiverDepartment,
                DepartmentName = DepartmentName(departments, tenderMessages.ReceiverDepartment),
                Message = tenderMessages.Message,
                FileName = tenderMessages.FileName,
                PhysicalPath = tenderMessages.PhysicalPath,
                MessageStatus = tenderMessages.MessageStatus,
                SentDate = tenderMessages.SentDate,
                ReceiveDate = tenderMessages.ReceiveDate
            });

            return Json(result);
        }

        private static int ParseId(string value)
        {
            int id;
            return int.TryParse(value, out id) ? id : 0;
        }

        private static string EmployeeName(System.Collections.Generic.Dictionary<int, ExceedERP.Core.Domain.Common.HRM.Person_Employee> employees, string receiver)
        {
            ExceedERP.Core.Domain.Common.HRM.Person_Employee employee;
            if (!employees.TryGetValue(ParseId(receiver), out employee))
            {
                return receiver;
            }

            var englishName = string.Join(" ", new[] { employee.FirstNameEnglish, employee.MiddleNameEnglish, employee.LastNameEnglish }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            var localName = string.Join(" ", new[] { employee.FirstName, employee.MiddleName, employee.LastName }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            var name = !string.IsNullOrWhiteSpace(englishName) ? englishName : localName;
            return string.IsNullOrWhiteSpace(employee.EmployeeCode) ? name : employee.EmployeeCode + " - " + name;
        }

        private void FillDisplayNames(TenderMessages message)
        {
            var employeeId = ParseId(message.Receiver);
            var departmentId = ParseId(message.ReceiverDepartment);
            var employees = _db.Person_Employee
                .Where(x => x.EmployeeId == employeeId)
                .ToList()
                .ToDictionary(x => x.EmployeeId);
            var departments = _db.MainCompanyStructures
                .Where(x => x.OrgStructureId == departmentId)
                .ToDictionary(x => x.OrgStructureId, x => x.Name);
            message.ReceiverName = EmployeeName(employees, message.Receiver);
            message.DepartmentName = DepartmentName(departments, message.ReceiverDepartment);
        }

        private static string DepartmentName(System.Collections.Generic.Dictionary<int, string> departments, string receiverDepartment)
        {
            string name;
            return departments.TryGetValue(ParseId(receiverDepartment), out name) ? name : receiverDepartment;
        }

        [AuthorizeRoles(ProcurementRoles.ProcurementTenderUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TenderMessages_Create([DataSourceRequest]DataSourceRequest request, TenderMessages tenderMessages, int id)
        {
            if (ModelState.IsValid)
            {
                var entity = new TenderMessages
                {

                    FileName = _uploadedFileName,
                    TenderId = id,
                    MessageStatus = MessageStatus.NotSeen,
                    PhysicalPath = _filePath,
                    Sender = User.Identity.Name,
                    Receiver = tenderMessages.Receiver,
                    ReceiverDepartment = tenderMessages.ReceiverDepartment,
                    Message = tenderMessages.Message,
                    SentDate = DateTime.Now,
                    ReceiveDate = DateTime.Now// should be nullable
                };

                _db.TenderMessages.Add(entity);
                _db.SaveChanges();
                tenderMessages.TenderMessagesId = entity.TenderMessagesId;
                FillDisplayNames(tenderMessages);
                #region operation log
                UserHelper.OperationLog(Request.UserHostAddress, "tender message", "Success", User.Identity.Name, $"created message {entity.TenderMessagesId} under record {entity.TenderId} ", Modules.Procurement);
                #endregion
            }

            return Json(new[] { tenderMessages }.ToDataSourceResult(request, ModelState));
        }

        [AuthorizeRoles(ProcurementRoles.ProcurementTenderUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TenderMessages_Update([DataSourceRequest]DataSourceRequest request, TenderMessages tenderMessages)
        {
            if (ModelState.IsValid)
            {
                var entity = new TenderMessages
                {
                    TenderMessagesId = tenderMessages.TenderMessagesId,
                    Sender = tenderMessages.Sender,
                    TenderId = tenderMessages.TenderId,
                    Receiver = tenderMessages.Receiver,
                    ReceiverDepartment = tenderMessages.ReceiverDepartment,
                    FileName = tenderMessages.FileName,
                    Message = tenderMessages.Message,
                    PhysicalPath = tenderMessages.PhysicalPath,
                    MessageStatus = tenderMessages.MessageStatus,
                    SentDate = tenderMessages.SentDate,
                    ReceiveDate = tenderMessages.ReceiveDate
                };

                _db.TenderMessages.Attach(entity);
                _db.Entry(entity).State = EntityState.Modified;
                _db.SaveChanges();
                FillDisplayNames(tenderMessages);
                #region operation log
                UserHelper.OperationLog(Request.UserHostAddress, "tender message", "Success", User.Identity.Name, $"updated message {entity.TenderMessagesId} under record {entity.TenderId} ", Modules.Procurement);
                #endregion
            }

            return Json(new[] { tenderMessages }.ToDataSourceResult(request, ModelState));
        }
        
        [HttpGet]
        public ActionResult FileDwonload(int id)
        {
            TenderMessages record = _db.TenderMessages.Find(id);
            record.MessageStatus = MessageStatus.Seen;
            _db.Entry(record).State = EntityState.Modified;
            _db.SaveChanges();
            return File(record.PhysicalPath, "application/force-download", Path.GetFileName(record.PhysicalPath));
        }

        [AuthorizeRoles(ProcurementRoles.ProcurementTenderUser)]
        [AcceptVerbs(HttpVerbs.Post)]
        public ActionResult TenderMessages_Destroy([DataSourceRequest]DataSourceRequest request, TenderMessages tenderMessages)
        {
            if (ModelState.IsValid)
            {
                var entity = new TenderMessages
                {
                    TenderMessagesId = tenderMessages.TenderMessagesId,
                    Sender = tenderMessages.Sender,
                    TenderId = tenderMessages.TenderId,
                    FileName = tenderMessages.FileName,
                    Receiver = tenderMessages.Receiver,
                    Message = tenderMessages.Message,
                    PhysicalPath = tenderMessages.PhysicalPath,
                    MessageStatus = tenderMessages.MessageStatus,
                    SentDate = tenderMessages.SentDate,
                    ReceiveDate = tenderMessages.ReceiveDate
                };

                _db.TenderMessages.Attach(entity);
                _db.TenderMessages.Remove(entity);
                _db.SaveChanges();
            }

            return Json(new[] { tenderMessages }.ToDataSourceResult(request, ModelState));
        }

        protected override void Dispose(bool disposing)
        {
            _db.Dispose();
            base.Dispose(disposing);
        }
    }
}
