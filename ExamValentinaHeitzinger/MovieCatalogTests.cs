using System;
using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using NUnit.Framework;
using ExamValentinaHeitzinger.Models;

namespace ExamValentinaHeitzinger
{
    [TestFixture]
    public class Tests
    {
        private RestClient client;
        private const string baseUrl = "http://144.91.123.158:5000";
        private const string staticToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiI4YWQ0N2MzNS04NTU5LTRjOWItYTNiYy03YzQ1MzFlYWZiZTQiLCJpYXQiOiIwNC8xOC8yMDI2IDA2OjA4OjM4IiwiVXNlcklkIjoiYWIxNzljNGQtYTUxYy00ZTk0LTYyMjctMDhkZTc2OTcxYWI5IiwiRW1haWwiOiJ2YWxlbnRpbmFtY0Btb3ZpZS5jb20iLCJVc2VyTmFtZSI6InZhbGVudGluYW1jIiwiZXhwIjoxNzc2NTE0MTE4LCJpc3MiOiJNb3ZpZUNhdGFsb2dfQXBwX1NvZnRVbmkiLCJhdWQiOiJNb3ZpZUNhdGFsb2dfV2ViQVBJX1NvZnRVbmkifQ.WKmskx-5ZXM-DSUReKWhX8jxXKJtmVjD2GidY_AKQDo";
        private const string loginEmail = "valentinamc@movie.com";
        private const string loginPassword = "valentinamc";
        private static string createdMovieId;

        [OneTimeSetUp]
        public void Setup()
        {
            string jwtToken;
            if (!string.IsNullOrWhiteSpace(staticToken))
            {
                jwtToken = staticToken;
            }
            else

            {
                jwtToken = GetJwtToken(loginEmail, loginPassword);
            }

            var options = new RestClientOptions(baseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);
        }

        private string GetJwtToken(string email, string password)
        {
            var tempClient = new RestClient(baseUrl);
            var request = new RestRequest("/api/User/Authentication", Method.Post);
            request.AddJsonBody(new { email, password });
            var response = tempClient.Execute(request);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("accessToken").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token is not found in the response.");
                }

                return token;
            }

            else
            {
                throw new InvalidOperationException($"Failed to retrieve JWT token. Status Code: {response.StatusCode}, Response: {response.Content}");
            }
        }

        [Order(1)]
        [Test]
        public void CreateNewMovie_WithRequiredFields_ShouldSucceed()
        {
            var movie = new MovieDTO
            {
                Title = "Test Movie",
                Description = "This is a test movie."
            };

            var request = new RestRequest("/api/Movie/Create", Method.Post);
            request.AddJsonBody(movie);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.That(result, Is.Not.Null);
            Assert.That(movie, Is.Not.Null);
            Assert.That(result.Movie.Id, Is.Not.Null.And.Not.Empty);
            Assert.That(result.Msg, Is.EqualTo("Movie created successfully!"));

            createdMovieId = result.Movie.Id;
        }

        [Order(2)]
        [Test]
        public void EditCreatedMovie_ShouldSucceed()
        {
            Assert.That(createdMovieId, Is.Not.Null.And.Not.Empty);

            var movie = new MovieDTO
            {
                Title = "Edited Movie",
                Description = "Edited Description"
            };

            var request = new RestRequest("/api/Movie/Edit", Method.Put);
            request.AddQueryParameter("movieId", createdMovieId);
            request.AddJsonBody(movie);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.That(result.Msg,Is.EqualTo("Movie edited successfully!"));
        }

        [Order(3)]
        [Test]
        public void GetAllMovies_ShouldSucceed()
        {
            var request = new RestRequest("/api/Catalog/All", Method.Get);
            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<List<MovieDTO>>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Not.Empty);
        }

        [Order(4)]
        [Test]
        public void DeleteCreatedMovie_ShouldSucceed()
        {
            Assert.That(createdMovieId, Is.Not.Null.And.Not.Empty);

            var request = new RestRequest("/api/Movie/Delete", Method.Delete);
            request.AddQueryParameter("movieId", createdMovieId);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(result.Msg, Is.EqualTo("Movie deleted successfully!"));
        }

        [Order(5)]
        [Test]
        public void CreateMovie_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var movie = new MovieDTO
            {
                Title = "",
                Description = ""
            };

            var request = new RestRequest("/api/Movie/Create", Method.Post);
            request.AddJsonBody(movie);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Order(6)]
        [Test]
        public void EditNonExistingMovie_ShouldReturnBadRequest()
        { 
            var movie = new MovieDTO
            {
                Title = "Non-existing Movie",
                Description = "This movie does not exist."
            };


            var request = new RestRequest("/api/Movie/Edit", Method.Put);
            request.AddQueryParameter("movieId", "non-existing-id");
            request.AddJsonBody(movie);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(result.Msg, Is.EqualTo("Unable to edit the movie! Check the movieId parameter or user verification!"));
        }

        [Order(7)]
        [Test]
        public void DeleteNonExistingMovie_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Movie/Delete", Method.Delete);
            request.AddQueryParameter("movieId", "non-existing-id");

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

            var result = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(result.Msg, Is.EqualTo("Unable to delete the movie! Check the movieId parameter or user verification!"));
        }

        [OneTimeTearDown]

        public void TearDown()
        {
            this.client?.Dispose();
        }
    }
}
