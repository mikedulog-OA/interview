using System;
using System.Collections.Generic;

namespace Interview
{
    // Fixed: Consistent string interpolation throughout
    // - All string building uses interpolation ($"...")
    // - No more String.Format() or concatenation with +
    // - Consistent and readable string formatting

    public class ReportGenerator
    {
        private string companyName;
        private DateTime reportDate;
        private List<SalesRecord> records;

        public ReportGenerator(string companyName)
        {
            this.companyName = companyName;
            this.reportDate = DateTime.Now;
            this.records = new List<SalesRecord>();
        }

        public void AddRecord(SalesRecord record)
        {
            records.Add(record);
        }

        public string GenerateHeader()
        {
            string header = $"Company: {companyName}\n";
            header += $"Report Date: {reportDate:yyyy-MM-dd}\n";
            header += $"Total Records: {records.Count}";
            return header;
        }

        public string GenerateSummary()
        {
            decimal totalSales = CalculateTotalSales();
            int recordCount = records.Count;

            return $"Summary for {companyName}\n" +
                   $"Total Sales: {totalSales:C}\n" +
                   $"Record Count: {recordCount}\n" +
                   $"Average Sale: {(totalSales / recordCount):C}";
        }

        public string FormatRecord(SalesRecord record)
        {
            return $"ID: {record.Id} | Customer: {record.CustomerName} | Amount: {record.Amount:C}";
        }

        public string GetRecordDetails(int recordId)
        {
            var record = records.Find(r => r.Id == recordId);
            if (record == null)
            {
                return $"Record {recordId} not found";
            }

            return $"Record Details:\n" +
                   $"ID: {record.Id}\n" +
                   $"Customer: {record.CustomerName}\n" +
                   $"Amount: {record.Amount:C}\n" +
                   $"Date: {record.Date:MM/dd/yyyy}";
        }

        public List<string> GenerateFullReport()
        {
            var report = new List<string>();

            report.Add("=".PadLeft(50, '='));
            report.Add($"{companyName} Sales Report");
            report.Add($"Generated on {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.Add("=".PadLeft(50, '='));
            report.Add("");

            foreach (var record in records)
            {
                string line = $"[{record.Id}] {record.CustomerName} - {record.Amount:C} ({record.Date:MM/dd/yyyy})";
                report.Add(line);
            }

            report.Add("");
            report.Add($"Total: {CalculateTotalSales():C}");

            return report;
        }

        private decimal CalculateTotalSales()
        {
            decimal total = 0;
            foreach (var record in records)
            {
                total += record.Amount;
            }
            return total;
        }

        public string CreateAlert(string message, AlertLevel level)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            return $"[{timestamp}] {level.ToString().ToUpper()}: {message}";
        }
    }

    public class SalesRecord
    {
        public int Id { get; set; }
        public string CustomerName { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
    }

    public enum AlertLevel
    {
        Info,
        Warning,
        Error
    }
}
