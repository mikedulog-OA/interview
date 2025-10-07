namespace Interview
{
    /*
     * Challenge 1: Implement a method that takes a list of integers and returns a new list containing only the even numbers.
     * Challenge 2: Implement a method that takes a string representing a date in the format "MM/DD/YYYY" and returns a DateTime object. The method should handle invalid formats gracefully.
     */
    public interface IUtilityService
    {
        IEnumerable<int> GetEvenNumbers(IEnumerable<int> numbers);
        DateTime? ParseDate(string dateString);

    }
}
