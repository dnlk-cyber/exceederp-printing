using ExceedERP.Core.Domain.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExceedERP.Core.Domain.Maintenance
{
    public class ExternalCustomerVehicleRegistration:Operations
    {
        public int ExternalCustomerVehicleRegistrationId { get; set; }
        public Guid EquipmentIdentityID { get; set; }
        [DisplayName("  Equipment Type ")]
        [Required]
        public Guid EquipmentTypeID { get; set; }
        [DisplayName(" Equipment Name ")]
        public Guid EquipmentNameID { get; set; }
        public string EquipmentName { get; set; }
       
        [DisplayName(" Condition ")]
        public string Condition { get; set; }
       
        [DisplayName(" Engine Model ")]
        public string EngineModel { get; set; }
        public int VehicleReceptionFormId { get; set; }
        [DisplayName(" Operator Name ")]
        public string OperatorName { get; set; }
        [DisplayName(" Engine Manufacturer ")]
        public string EngineManufacturer { get; set; }
        public string Model { get; set; }
        public bool IsReturned { get; set; }      
       
        public string Color { get; set; }

        [DisplayName("  Tire Size")]
        public string TyreSize { get; set; }
        //public decimal? FuelTankerCapacity { get; set; }

        [DisplayName("Plate Number")]
        public string PlateNumber { get; set; }
        [DisplayName(" Engine Serial No")]

        public string EngineNumber { get; set; }
        [DisplayName(" IFRS Condition ")]
        public string IFRSCondition { get; set; }
        [DisplayName(" Chassis Number ")]

        public string ChasisNumber { get; set; }
        
        [DisplayName(" Current Hour/OdoMeter   ")]
        public decimal CurentOdoMeter { get; set; }
        public decimal LastMaintenanceOdometer { get; set; }
       
        [DisplayName(" Serial Number   ")]
        public string SerialNo { get; set; }       
        [DisplayName("Status")]
        public string ApprovalStatus { get; set; }
    }
    public class ExternalCustomerVehicleValidation:TrackUserSettingOperation
    {
        public int ExternalCustomerVehicleValidationId { get; set; }
        public int parentId { get; set; }
        public string Status { get; set; }
        public string Remark { get; set; }
    }
}
