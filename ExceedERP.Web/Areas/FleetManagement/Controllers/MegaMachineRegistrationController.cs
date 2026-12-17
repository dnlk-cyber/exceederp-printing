using ExceedERP.Core.Domain.FleetManagement;
using ExceedERP.Web.Helpers;

namespace ExceedERP.Web.Areas.FleetManagement.Controllers
{
    [AuthorizeRoles(FleetManagementRoles.RegistrationUser, FleetManagementRoles.RegistrationApprover)]
    public class MegaMachineRegistrationController : EquipmentRegistrationController
    {
    }
}
