using System;
using System.Collections.Generic;
using System.Linq;

namespace ExceedERP.Web.Areas.HRM.Controllers.Profile
{
    internal static class EmployeeExperienceTimeline
    {
        internal static (int InternalDays, int ExternalDays) Count(
            DateTime today, DateTime hired, DateTime birth,
            IEnumerable<(DateTime From, bool IsCurrent)> placements,
            IEnumerable<(DateTime From, DateTime To)> histories,
            IEnumerable<(DateTime From, DateTime To)> previousEmployment,
            IEnumerable<DateTime> separations)
        {
            today = today.Date;
            hired = hired.Date;
            birth = birth.Date;

            var terminationDates = separations.Select(date => date.Date)
                .Where(date => date > birth && date <= today).OrderBy(date => date).ToArray();
            var assignments = placements.Where(p => IsValidStart(p.From.Date, birth, today))
                .GroupBy(p => p.From.Date)
                .Select(group => (From: group.Key, IsCurrent: group.Any(p => p.IsCurrent)))
                .OrderBy(p => p.From).ToArray();

            var internalPeriods = ValidPeriods(histories, birth, today).ToList();
            for (int i = 0; i < assignments.Length; i++)
            {
                var assignment = assignments[i];
                var next = i + 1 < assignments.Length ? assignments[i + 1].From : today;
                var separation = terminationDates.FirstOrDefault(date => date > assignment.From && date <= next);
                var end = separation != default(DateTime) ? separation : next;
                if (separation == default(DateTime) && i == assignments.Length - 1 && !assignment.IsCurrent)
                    continue;

                internalPeriods.Add((assignment.From, end));
            }

            // Some legacy employees have a hire date but no placement record covering their first stint.
            var firstRecordedStart = internalPeriods.Select(period => period.From)
                .Concat(assignments.Select(assignment => assignment.From)).DefaultIfEmpty(today).Min();
            if ((internalPeriods.Count > 0 || assignments.Length > 0) &&
                IsValidStart(hired, birth, today) && hired < firstRecordedStart)
            {
                var separation = terminationDates.FirstOrDefault(date => date >= hired && date < firstRecordedStart);
                internalPeriods.Add((hired, separation == default(DateTime) ? firstRecordedStart : separation));
            }

            var internalDays = CountUniqueDays(internalPeriods);
            var allDays = CountUniqueDays(internalPeriods.Concat(ValidPeriods(previousEmployment, birth, today)));
            return (internalDays, allDays - internalDays);
        }

        private static bool IsValidStart(DateTime date, DateTime birth, DateTime today)
        {
            return date > DateTime.MinValue && date >= birth && date <= today;
        }

        private static IEnumerable<(DateTime From, DateTime To)> ValidPeriods(
            IEnumerable<(DateTime From, DateTime To)> periods, DateTime birth, DateTime today)
        {
            return periods.Select(period => (From: period.From.Date, To: period.To.Date > today ? today : period.To.Date))
                .Where(period => IsValidStart(period.From, birth, today) && period.From < period.To);
        }

        private static int CountUniqueDays(IEnumerable<(DateTime From, DateTime To)> periods)
        {
            int days = 0;
            var coveredUntil = DateTime.MinValue;
            foreach (var period in periods.OrderBy(period => period.From))
            {
                var start = period.From > coveredUntil ? period.From : coveredUntil;
                if (period.To > start)
                {
                    days += (period.To - start).Days;
                    coveredUntil = period.To;
                }
            }
            return days;
        }
    }
}
