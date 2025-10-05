using System;
using System.Collections.Generic;

namespace Interview
{
    // Code Review Challenge: Fix inconsistent string formatting and concatenation
    // Mix of string concatenation, interpolation, and Format() calls should be standardized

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
            string header = "Company: " + companyName + "\n";
            header = header + "Report Date: " + reportDate.ToString("yyyy-MM-dd") + "\n";
            header = header + "Total Records: " + records.Count.ToString();
            return header;
        }

        public string GenerateSummary()
        {
            decimal totalSales = CalculateTotalSales();
            int recordCount = records.Count;

            return $"Summary for {companyName}\n" +
                   String.Format("Total Sales: {0:C}\n", totalSales) +
                   "Record Count: " + recordCount + "\n" +
                   $"Average Sale: {(totalSales / recordCount):C}";
        }

        public string FormatRecord(SalesRecord record)
        {
            string output = String.Format("ID: {0} | ", record.Id);
            output += "Customer: " + record.CustomerName + " | ";
            output = output + String.Format("Amount: {0:C}", record.Amount);
            return output;
        }

        public string GetRecordDetails(int recordId)
        {
            var record = records.Find(r => r.Id == recordId);
            if (record == null)
            {
                return "Record " + recordId.ToString() + " not found";
            }

            return $"Record Details:\n" +
                   "ID: " + record.Id + "\n" +
                   String.Format("Customer: {0}\n", record.CustomerName) +
                   $"Amount: {record.Amount:C}\n" +
                   "Date: " + record.Date.ToString("MM/dd/yyyy");
        }

        public List<string> GenerateFullReport()
        {
            var report = new List<string>();

            report.Add("=".PadLeft(50, '='));
            report.Add(String.Format("{0} Sales Report", companyName));
            report.Add("Generated on " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.Add("=".PadLeft(50, '='));
            report.Add("");

            foreach (var record in records)
            {
                string line = $"[{record.Id}] " + record.CustomerName +
                             " - " + String.Format("{0:C}", record.Amount) +
                             " (" + record.Date.ToString("MM/dd/yyyy") + ")";
                report.Add(line);
            }

            report.Add("");
            report.Add("Total: " + CalculateTotalSales().ToString("C"));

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
            return "[" + timestamp + "] " + level.ToString().ToUpper() + ": " + message;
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
