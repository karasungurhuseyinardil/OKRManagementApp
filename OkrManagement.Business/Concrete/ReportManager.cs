using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;
using System.Text;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.ViewModel.Report;

namespace OkrManagement.Business.Concrete
{
    public class ReportManager : IReportService
    {
        /// <summary>
        /// Semicolon, not comma: Excel in a Turkish locale splits on this one, and
        /// a comma-separated file lands in a single column.
        /// </summary>
        private const char Separator = ';';

        private readonly IReportDal _reportDal;
        private readonly IMessageLocalizer _localizer;
        private readonly ILogger<ReportManager> _logger;

        public ReportManager(IReportDal reportDal, IMessageLocalizer localizer,
            ILogger<ReportManager> logger)
        {
            _reportDal = reportDal;
            _localizer = localizer;
            _logger = logger;
        }

        public async Task<IDataResult<PeriodReportViewModel>> GetPeriodReportAsync(int periodId)
        {
            try
            {
                var report = await _reportDal.GetPeriodReportAsync(periodId);
                if (report is null)
                {
                    return new ErrorDataResult<PeriodReportViewModel>(Messages.PeriodNotFound, (int)HttpStatusCode.NotFound);
                }

                return new SuccessDataResult<PeriodReportViewModel>(report, Messages.ReportGenerated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ReportManager.GetPeriodReportAsync failed for period {PeriodId}.", periodId);
                return new ErrorDataResult<PeriodReportViewModel>(Messages.ReportFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        public async Task<IDataResult<(string FileName, byte[] Content)>> ExportPeriodReportAsync(int periodId)
        {
            var report = await GetPeriodReportAsync(periodId);
            if (report is IErrorResult error)
            {
                return new ErrorDataResult<(string, byte[])>(
                    error.Message, error.StatusCode, error.MessageArgs?.ToArray());
            }

            try
            {
                var csv = BuildCsv(report.Data);

                // With the BOM, Excel opens the file as UTF-8 and Turkish
                // characters survive; without it they do not. GetBytes never emits
                // the preamble on its own, so it is prepended here.
                var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
                var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(csv)).ToArray();

                return new SuccessDataResult<(string, byte[])>(
                    ($"okr-report-{report.Data.PeriodName}.csv", bytes), Messages.ReportGenerated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ReportManager.ExportPeriodReportAsync failed for period {PeriodId}.", periodId);
                return new ErrorDataResult<(string, byte[])>(Messages.ReportFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        private string BuildCsv(PeriodReportViewModel report)
        {
            var builder = new StringBuilder();

            // The person who asked for the file reads its header row, so it is
            // written in the language they asked in.
            builder.Append(Escape(_localizer.Render(Messages.CsvPeriod))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvStart))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvEnd))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvDepartment))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvPeople))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvObjectives))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvCompleted))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvAtRisk))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvCancelled))).Append(Separator)
                .Append(Escape(_localizer.Render(Messages.CsvAverageProgress)))
                .AppendLine();

            foreach (var department in report.Departments)
            {
                AppendRow(builder, report, department.DepartmentName, department.UserCount,
                    department.ObjectiveCount, department.CompletedObjectiveCount,
                    department.AtRiskObjectiveCount, department.CancelledObjectiveCount,
                    department.AverageProgress);
            }

            // A total line, so the file answers the headline question without the
            // reader having to sum the rows themselves.
            AppendRow(builder, report, _localizer.Render(Messages.CsvTotal),
                report.Departments.Sum(d => d.UserCount),
                report.ObjectiveCount, report.CompletedObjectiveCount,
                report.AtRiskObjectiveCount, report.CancelledObjectiveCount,
                report.AverageProgress);

            return builder.ToString();
        }

        private static void AppendRow(StringBuilder builder, PeriodReportViewModel report, string label,
            int userCount, int objectiveCount, int completed, int atRisk, int cancelled, int averageProgress)
        {
            builder.Append(Escape(report.PeriodName)).Append(Separator)
                .Append(report.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(Separator)
                .Append(report.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(Separator)
                .Append(Escape(label)).Append(Separator)
                .Append(userCount).Append(Separator)
                .Append(objectiveCount).Append(Separator)
                .Append(completed).Append(Separator)
                .Append(atRisk).Append(Separator)
                .Append(cancelled).Append(Separator)
                .Append(averageProgress)
                .AppendLine();
        }

        /// <summary>
        /// Quotes a field that contains the separator, a quote or a newline, so a
        /// department named "Ar-Ge; Inovasyon" cannot shift every later column.
        /// One that starts like a formula gets a leading apostrophe, or a name such
        /// as "=HYPERLINK(...)" would run in the spreadsheet of whoever opens it.
        /// </summary>
        private static string Escape(string value)
        {
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            {
                value = "'" + value;
            }

            if (!value.Contains(Separator) && !value.Contains('"') && !value.Contains('\n'))
            {
                return value;
            }

            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}
