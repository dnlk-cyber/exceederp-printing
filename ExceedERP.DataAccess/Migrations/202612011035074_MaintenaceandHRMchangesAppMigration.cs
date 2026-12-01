namespace ExceedERP.DataAccess.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class MaintenaceandHRMchangesAppMigration : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "Maintenance.ExternalCustomerVehicleRegistration",
                c => new
                    {
                        ExternalCustomerVehicleRegistrationId = c.Int(nullable: false, identity: true),
                        EquipmentIdentityID = c.Guid(nullable: false),
                        EquipmentTypeID = c.Guid(nullable: false),
                        EquipmentNameID = c.Guid(nullable: false),
                        EquipmentName = c.String(),
                        Condition = c.String(),
                        EngineModel = c.String(),
                        VehicleReceptionFormId = c.Int(nullable: false),
                        OperatorName = c.String(),
                        EngineManufacturer = c.String(),
                        Model = c.String(),
                        IsReturned = c.Boolean(nullable: false),
                        Color = c.String(),
                        TyreSize = c.String(),
                        PlateNumber = c.String(),
                        EngineNumber = c.String(),
                        IFRSCondition = c.String(),
                        ChasisNumber = c.String(),
                        CurentOdoMeter = c.Decimal(nullable: false, precision: 18, scale: 2),
                        LastMaintenanceOdometer = c.Decimal(nullable: false, precision: 18, scale: 2),
                        SerialNo = c.String(),
                        ApprovalStatus = c.String(),
                        Status = c.String(),
                        Remark = c.String(),
                        IsVoid = c.Boolean(nullable: false),
                        VoidBy = c.String(),
                        VoidTime = c.DateTime(),
                        IsOnlineApproved = c.Boolean(nullable: false),
                        OnlineApprovedBy = c.String(),
                        OnlineApprovedTime = c.DateTime(),
                        IsOnlineTransferred = c.Boolean(nullable: false),
                        IsOnlineTransferredBy = c.String(),
                        OnlineTransferredTime = c.DateTime(),
                        IsSendForApproval = c.Boolean(nullable: false),
                        OrgBranchName = c.String(),
                        SendForApprovalBy = c.String(),
                        SendForApprovalTime = c.DateTime(),
                        DateCreated = c.DateTime(),
                        LastModified = c.DateTime(),
                        CreatedBy = c.String(),
                        ModifiedBy = c.String(),
                    })
                .PrimaryKey(t => t.ExternalCustomerVehicleRegistrationId);
            
            CreateTable(
                "Maintenance.ExternalCustomerVehicleValidation",
                c => new
                    {
                        ExternalCustomerVehicleValidationId = c.Int(nullable: false, identity: true),
                        parentId = c.Int(nullable: false),
                        Status = c.String(),
                        Remark = c.String(),
                        DateCreated = c.DateTime(),
                        LastModified = c.DateTime(),
                        CreatedBy = c.String(),
                        ModifiedBy = c.String(),
                    })
                .PrimaryKey(t => t.ExternalCustomerVehicleValidationId);
            
            AddColumn("Maintenance.ExternalMaintenancePaymentRequestDetail", "CostCategory", c => c.Int(nullable: false));
            AddColumn("Maintenance.ExternalServiceCenterPayment", "CostCategory", c => c.Int(nullable: false));
            AddColumn("Maintenance.JobRequests", "DivisionId", c => c.Int(nullable: false));
            AddColumn("Maintenance.JobRequests", "IsExternalCustomer", c => c.Boolean(nullable: false));
            AddColumn("Maintenance.MaintenancePlan", "DepartmentId", c => c.Int());
            AlterColumn("Maintenance.JobOrderDetail", "ServiceID", c => c.Guid());
        }
        
        public override void Down()
        {
            AlterColumn("Maintenance.JobOrderDetail", "ServiceID", c => c.Guid(nullable: false));
            DropColumn("Maintenance.MaintenancePlan", "DepartmentId");
            DropColumn("Maintenance.JobRequests", "IsExternalCustomer");
            DropColumn("Maintenance.JobRequests", "DivisionId");
            DropColumn("Maintenance.ExternalServiceCenterPayment", "CostCategory");
            DropColumn("Maintenance.ExternalMaintenancePaymentRequestDetail", "CostCategory");
            DropTable("Maintenance.ExternalCustomerVehicleValidation");
            DropTable("Maintenance.ExternalCustomerVehicleRegistration");
        }
    }
}
