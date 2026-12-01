using System;

namespace ExceedERP.Core.Domain.Maintenance
{
    // Read-only rows for the PM Scheduler "Maintenance History" detail.
    public class PmHistoryRequestVm
    {
        public Guid JobRequestId { get; set; }
        public int RequestNo { get; set; }
        public DateTime? RequestDate { get; set; }
        public bool IsPM { get; set; }
        public string MaintenanceCenter { get; set; }
        public string Causes { get; set; }
        public string OperatorName { get; set; }
        public decimal Odometer { get; set; }
        public string Status { get; set; }
        public string JobOrderStatus { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public int? JobOrderNum { get; set; }
        public DateTime? DateIssued { get; set; }
        public DateTime? DateCompleted { get; set; }
        public string ServiceCenterStatus { get; set; }
    }

    public class PmHistoryServiceCenterVm
    {
        public Guid ServiceCenterJobId { get; set; }
        public string ServiceCenter { get; set; }
        public string WorkExecuted { get; set; }
        public DateTime? DateIssued { get; set; }
        public DateTime? DateCompleted { get; set; }
        public string PercentCompleted { get; set; }
        public string Status { get; set; }
        public bool IsExternal { get; set; }
        public bool IsRework { get; set; }
    }

    public class PmHistoryRequestedPartVm
    {
        public int StoreRequisitionItemID { get; set; }
        public int StoreRequisitionID { get; set; }
        public string ServiceCenter { get; set; }
        public string Reference { get; set; }
        public DateTime RequestDate { get; set; }
        public string ItemCategory { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string UoM { get; set; }
        public decimal RequestedQuantity { get; set; }
        public decimal ApprovedQuantity { get; set; }
        public string Status { get; set; }
        public bool IsFullfilled { get; set; }
    }

    public class PmHistoryIssuedPartVm
    {
        public int IssueItemID { get; set; }
        public int IssueID { get; set; }
        public int StoreRequisitionID { get; set; }
        public string ServiceCenter { get; set; }
        public string Reference { get; set; }
        public DateTime? IssueDate { get; set; }
        public string StoreCode { get; set; }
        public string ItemCategory { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string UoM { get; set; }
        public decimal IssuedQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
    }
}
