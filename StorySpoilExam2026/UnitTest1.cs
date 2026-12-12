using RestSharp;
using RestSharp.Authenticators;
using StorySpoilExam2026.DTO;
using System.Net;
using System.Text.Json;

namespace StorySpoilExam2026
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string Email = "simo12@12.com";
        private const string UserName = "simo12";
        private const string Password = "simo121212";

        private static RestClient client = null;
        private static string? lastCreatedStoryId;


        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);

            loginRequest.AddJsonBody(new
            {
                userName = UserName,
                password = Password
            });

            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(
                loginResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                "Authentication failed");

            Assert.That(
                loginResponse.Content,
                Is.Not.Null.And.Not.Empty,
                "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);

            string token = document.RootElement
                .GetProperty("accessToken")
                .GetString();

            Assert.That(
                token,
                Is.Not.Null.And.Not.Empty,
                "Access token is null or empty");

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }


        [Test, Order(1)]
        public async Task CreateStory_WithRequiredFields_ShouldBeCreated()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Test story",
                Description = "Story created by an automated test.",
                Url = string.Empty
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);
            Assert.That(response.Data, Is.Not.Null);
            Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

            lastCreatedStoryId = response.Data.StoryId;
        }

        [Test, Order(2)]
        public async Task EditCreatedStory_ShouldBeEdited()
        {
            Assert.That(
                lastCreatedStoryId,
                Is.Not.Null.And.Not.Empty,
                "StoryId was not saved from the creation test");

            var request = new RestRequest(
                $"/api/Story/Edit/{lastCreatedStoryId}",
                Method.Put);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Story edited by an automated test.",
                Url = string.Empty
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);
            Assert.That(
                response.Data!.Msg,
                Does.Contain("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStories_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(
                response.Content,
                Is.Not.Null.And.Not.Empty,
                "Stories response is null or empty");

            using JsonDocument document = JsonDocument.Parse(response.Content);

            Assert.That(
                document.RootElement.GetArrayLength(),
                Is.GreaterThan(0),
                "Stories array is empty");
        }

        [Test, Order(4)]
        public async Task DeleteCreatedStory_ShouldBeDeletedSuccessfully()
        {
            Assert.That(
                lastCreatedStoryId,
                Is.Not.Null.And.Not.Empty,
                "StoryId was not saved from the creation test");

            var request = new RestRequest(
                $"/api/Story/Delete/{lastCreatedStoryId}",
                Method.Delete);

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(
                response.Data!.Msg,
                Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);

            request.AddJsonBody(new StoryDTO
            {
                Title = null,
                Description = null,
                Url = string.Empty
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStory_ShouldReturnNotFound()
        {
            string nonExistingStoryId = Guid.NewGuid().ToString();

            var request = new RestRequest(
                $"/api/Story/Edit/{nonExistingStoryId}",
                Method.Put);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing story",
                Description = "This story does not exist.",
                Url = string.Empty
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound),
                response.Content);

            Assert.That(response.Data!.Msg,Does.Contain("No spoilers"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            string nonExistingStoryId = Guid.NewGuid().ToString();

            var request = new RestRequest(
                $"/api/Story/Delete/{nonExistingStoryId}",
                Method.Delete);

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(
                response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);

            Assert.That(response.Data!.Msg,Does.Contain("Unable to delete this story spoiler!"));
        }
    }
}
