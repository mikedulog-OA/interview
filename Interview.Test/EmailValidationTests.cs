using InterviewPR.Features;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Interview.Test
{
    // Unit Tests
    public class EmailValidationTests
    {
        [Theory]
        [InlineData("test@example.com", true)]
        [InlineData("invalid.email", false)]
        [InlineData("test@tempmail.com", false)]
        [InlineData("", false)]
        public void CustomEmailValidation_ValidatesCorrectly(string email, bool expectedValid)
        {
            var validator = new CustomEmailValidationAttribute();
            var context = new ValidationContext(new object()) { MemberName = "Email" };

            var result = validator.GetValidationResult(email, context);

            if (expectedValid)
                Assert.Equal(ValidationResult.Success, result);
            else
                Assert.NotEqual(ValidationResult.Success, result);
        }
    }
}
