namespace ExceedERP.DataAccess.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class LeaveRequestrteMigration : DbMigration
    {
        public override void Up()
        {
            AddColumn("EXCEED.ApplicantScreening", "GeneratedEmployeeId", c => c.Int());
        }
        
        public override void Down()
        {
            DropColumn("EXCEED.ApplicantScreening", "GeneratedEmployeeId");
        }
    }
}
