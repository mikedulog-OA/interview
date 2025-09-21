/*
  You have been given a task to write an extension method that takes a list of integers and returns a list of all odd numbers.

  The method should be efficient and handle edge cases such as an empty list or a list with no odd numbers.
  Write an extension method that returns a list of all odd numbers

  Knows what an Extension Method is
*/

using System.Collections.Concurrent;

static class Extensions
{
    public static IEnumerable<int> SplitResultBasedOnComparator(this IEnumerable<int> list)
    {
        var odd = new List<int>();

        foreach (var item in list)
        {
            if (item % 2 == 1)
                odd.Add(item);
        }
        return odd;
    }

    /* 
      The previous extension method returns a list of evens. 
      What if we wanted to return 2 lists where one is even and the other is odd  
      Knows what a Tuple is

    */

    public static (IEnumerable<int> odd, IEnumerable<int> even) SplitResultBasedOnComparatorTwo(this IEnumerable<int> list)
    {
        var odd = new List<int>();
        var even = new List<int>();

        foreach (var item in list)
        {
            if (item % 2 == 1)
                odd.Add(item);
            else
                even.Add(item);
        }
        return (odd, even);
    }

    /*
      The previous extention method works when we return 2 lists for even and odd numbers.
      What if instead of even and odd how could we make it dynamic. 
      For Example instead of even and odd what if i wanted to put all the integers that were divisible by 5 in 1 list and everything else in another
      or i want to put only numbers that are divible by 10 in 1 and everything else in another

      Knows Function parameters
    */
    public static (IEnumerable<int> matched, IEnumerable<int> unmatched) SplitResultBasedOnComparator(this IEnumerable<int> list, Func<int, bool> comparator)
    {
        var matched = new List<int>();
        var unmatched = new List<int>();

        foreach (var item in list)
        {
            if (comparator(item))
                matched.Add(item);
            else
                unmatched.Add(item);
        }
        return (matched, unmatched);
    }

    /*
     The previous extention method works only for integers. How would we do this for any type?

     Knows Generics

    */
    public static (IEnumerable<T> matched, IEnumerable<T> unmatched) SplitResultBasedOnComparator<T>(this IEnumerable<T> list, Func<T, bool> comparator)
    {
        var matched = new List<T>();
        var unmatched = new List<T>();

        foreach (var item in list)
        {
            if (comparator(item))
                matched.Add(item);
            else
                unmatched.Add(item);
        }
        return (matched, unmatched);
    }

    /*
     You profile the code and you notice that this method is taking a long time to process. How would you address this problem?

     Knows Concurrency
    */
    public static (IEnumerable<T> matched, IEnumerable<T> unmatched) SplitResultBasedOnComparatorParallel<T>(this IEnumerable<T> list, Func<T, bool> comparator)
    {
        var matched = new ConcurrentBag<T>();
        var unmatched = new ConcurrentBag<T>();

        Parallel.ForEach(list, item =>
        {
            if (comparator(item))
                matched.Add(item);
            else
                unmatched.Add(item);
        });

        return (matched, unmatched);
    }
}