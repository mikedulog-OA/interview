using Moq;
using InterviewPR.Services;
using Microsoft.Extensions.Logging;

namespace Interview.Test
{
    public class UserServiceTests
    {
        [Fact]
        public void GetUserDisplayName_UserNotFound_ReturnsUnknownUser()
        {
            var logger = Mock.Of<ILogger<UserService>>();
            var repository = Mock.Of<IUserRepository>(r => r.GetById(It.IsAny<int>()) == null);
            var service = new UserService(logger, repository);

            var result = service.GetUserDisplayName(1);

            Assert.Equal("Unknown User", result);
        }

        [Fact]
        public void GetUserDisplayName_ProfileIsNull_ReturnsUsername()
        {
            var logger = Mock.Of<ILogger<UserService>>();
            var user = new User { Id = 1, Username = "testuser", Profile = null };
            var repository = Mock.Of<IUserRepository>(r => r.GetById(1) == user);
            var service = new UserService(logger, repository);

            var result = service.GetUserDisplayName(1);

            Assert.Equal("testuser", result);
        }
    }
}