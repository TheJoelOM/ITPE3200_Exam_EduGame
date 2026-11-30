using System.Security.Claims;
using EduGameMVC.Controllers;
using EduGameMVC.DAL;
using EduGameMVC.Models;
using EduGameMVC.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace EduGameMVC.Tests.Controllers;

/// <summary>
/// Negative unit tests for QuestionsController: not found, access denied and invalid input.
/// The repositories are NSubstitute fakes, so no database is used.
/// </summary>
public class QuestionsControllerTests
{
    private const string UserId = "user-1";

    private readonly IQuestionRepository _questionRepository = Substitute.For<IQuestionRepository>();
    private readonly ISubjectRepository _subjectRepository = Substitute.For<ISubjectRepository>();
    private readonly ILogger<QuestionsController> _logger = Substitute.For<ILogger<QuestionsController>>();
    private readonly QuestionsController _controller;

    public QuestionsControllerTests()
    {
        _controller = new QuestionsController(_questionRepository, _subjectRepository, _logger);

        // Pretend a normal (non-admin) user is signed in.
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "TestAuth"));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    // Negative test: a question that does not exist gives 404 Not Found.
    [Fact]
    public async Task Details_QuestionDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _questionRepository.GetByIdAsync(99).Returns((Question?)null);

        // Act
        var result = await _controller.Details(99);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    // Negative test: a user cannot open another user's question (access denied is shown as Not Found).
    [Fact]
    public async Task Edit_QuestionOwnedByAnotherUser_ReturnsNotFound()
    {
        // Arrange: the question belongs to a private subject owned by someone else.
        var otherUsersQuestion = new Question
        {
            Id = 5,
            QuestionText = "Someone else's question",
            SubjectId = 2,
            Subject = new Subject { Id = 2, Name = "Private", OwnerId = "other-user", IsShared = false }
        };
        _questionRepository.GetByIdAsync(5).Returns(otherUsersQuestion);

        // Act
        var result = await _controller.Edit(5);

        // Assert: the user is not allowed to see it, so the controller answers NotFound.
        Assert.IsType<NotFoundResult>(result);
    }

    // Negative test: invalid form input shows the form again and nothing is saved.
    [Fact]
    public async Task Create_InvalidModel_ReturnsViewAndDoesNotSave()
    {
        // Arrange
        var subject = new Subject { Id = 1, Name = "Web", OwnerId = UserId, IsShared = false };
        _subjectRepository.GetByIdAsync(1).Returns(subject);
        _subjectRepository.GetAccessibleAsync(UserId).Returns(new List<Subject> { subject });

        var model = new QuestionViewModel { SubjectId = 1 };
        _controller.ModelState.AddModelError(nameof(QuestionViewModel.QuestionText), "The question text is required.");

        // Act
        var result = await _controller.Create(model);

        // Assert: the form is shown again with the same model, and nothing is saved.
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(model, viewResult.Model);
        await _questionRepository.DidNotReceive().AddAsync(Arg.Any<Question>());
    }
}
