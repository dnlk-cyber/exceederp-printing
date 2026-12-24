using System.Globalization;
using System.Threading;
using ExceedERP.Reporting.SharedDesigners;
using Telerik.Reporting;
using Telerik.Reporting.Drawing;

namespace ExceedERP.Reporting.HRM.HRM
{
    /// <summary>
    /// Summary description for Report1.
    /// </summary>
    public partial class rptRecruitmentSummary : Telerik.Reporting.Report
    {
        public rptRecruitmentSummary()
        {
            //
            // Required for telerik Reporting designer support
            //

            Thread.CurrentThread.CurrentCulture = CultureInfo.CurrentCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.CurrentUICulture;
            InitializeComponent();

            DataSource = HeaderObjectDataSource;
            AddIsoHeader();
        }

        private void AddIsoHeader()
        {
            const double headerSpace = 1.15;
            foreach (ReportItem item in reportHeaderSection1.Items)
            {
                item.Location = new PointU(item.Location.X, item.Location.Y + Unit.Inch(headerSpace));
            }
            reportHeaderSection1.Height += Unit.Inch(headerSpace);

            ReportParameters.Add(new ReportParameter
            {
                Name = "FormNumber",
                AllowNull = true
            });
            var source = new InstanceReportSource { ReportDocument = new HeaderSubReportLandScape() };
            source.Parameters.Add(new Parameter("FormTitle", "Result Announcement"));
            source.Parameters.Add(new Parameter("FormNumber", "= Parameters.FormNumber.Value"));

            reportHeaderSection1.Items.Add(new SubReport
            {
                Name = "isoHeader",
                Location = new PointU(Unit.Inch(0.1), Unit.Inch(0)),
                Size = new SizeU(Unit.Inch(9.3), Unit.Inch(1.02)),
                ReportSource = source
            });
        }
    }
}
