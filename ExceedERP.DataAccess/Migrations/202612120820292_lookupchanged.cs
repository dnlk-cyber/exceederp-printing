namespace ExceedERP.DataAccess.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class lookupchanged : DbMigration
    {
        public override void Up()
        {
            AddColumn("Common.Lookup", "StandardEducationLevel", c => c.Int());
        }
        
        public override void Down()
        {
            DropColumn("Common.Lookup", "StandardEducationLevel");
        }
    }
}
