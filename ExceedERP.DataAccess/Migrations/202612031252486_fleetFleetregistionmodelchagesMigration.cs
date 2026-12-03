namespace ExceedERP.DataAccess.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class fleetFleetregistionmodelchagesMigration : DbMigration
    {
        public override void Up()
        {
            AddColumn("FleetManagement.Fleets", "OrgStructureId", c => c.Int());
            AddColumn("FleetManagement.Fleets", "DivisionId", c => c.Int());
        }
        
        public override void Down()
        {
            DropColumn("FleetManagement.Fleets", "DivisionId");
            DropColumn("FleetManagement.Fleets", "OrgStructureId");
        }
    }
}
