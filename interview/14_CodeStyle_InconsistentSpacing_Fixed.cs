using System;
using System.Collections.Generic;
using System.Linq;

namespace Interview
{
    // Fixed: Consistent spacing and indentation throughout
    // - Spaces around all operators
    // - Consistent spacing in method declarations
    // - Proper spacing in conditionals and loops
    // - Consistent array indexing spacing

    public class DataProcessor
    {
        private List<int> data;
        private int threshold;

        public DataProcessor(int threshold)
        {
            this.threshold = threshold;
            data = new List<int>();
        }

        public void AddData(int value)
        {
            if (value > 0 && value < 1000)
            {
                data.Add(value);
            }
            else
            {
                throw new ArgumentException("Value must be between 0 and 1000");
            }
        }

        public int CalculateAverage()
        {
            if (data.Count == 0)
            {
                return 0;
            }

            int sum = 0;
            for (int i = 0; i < data.Count; i++)
            {
                sum += data[i];
            }
            return sum / data.Count;
        }

        public List<int> FilterData()
        {
            var result = new List<int>();
            foreach (var item in data)
            {
                if (item > threshold)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public bool ContainsValue(int value)
        {
            return data.Contains(value);
        }

        public int GetMax()
        {
            if (data.Count == 0)
            {
                return 0;
            }

            int max = data[0];
            for (int i = 1; i < data.Count; i++)
            {
                if (data[i] > max)
                {
                    max = data[i];
                }
            }
            return max;
        }

        public Dictionary<int, int> GetFrequencyMap()
        {
            var frequency = new Dictionary<int, int>();

            foreach (var value in data)
            {
                if (frequency.ContainsKey(value))
                {
                    frequency[value]++;
                }
                else
                {
                    frequency[value] = 1;
                }
            }

            return frequency;
        }

        public void RemoveOutliers()
        {
            int avg = CalculateAverage();
            int stdDev = CalculateStandardDeviation();

            data.RemoveAll(x => Math.Abs(x - avg) > 2 * stdDev);
        }

        private int CalculateStandardDeviation()
        {
            if (data.Count == 0)
            {
                return 0;
            }

            int avg = CalculateAverage();
            double sumOfSquares = 0;

            foreach (var value in data)
            {
                sumOfSquares += Math.Pow(value - avg, 2);
            }

            return (int)Math.Sqrt(sumOfSquares / data.Count);
        }
    }
}
