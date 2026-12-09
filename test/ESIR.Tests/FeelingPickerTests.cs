using Xunit;
using Bunit;
using ESIR.Web.Services;
using ESIR.Web.Components.Shared;
using Microsoft.Extensions.DependencyInjection;

public class FeelingPickerTests : BunitContext
{
  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingHappyShowsHappyMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Happy emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Happy").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("I'm happy to see you!", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingNeutralShowsNeutralMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Neutral emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Neutral").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("Hello! I'm ESIR.", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingSadShowsSadMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Sad emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Sad").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("I'm here with you.", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingStressedShowsStressedMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Stressed emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Stressed").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("Let's breathe together. In... and out.", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingAngryShowsAngryMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Angry emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Angry").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("It's okay to feel this. Want to take a pause?", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingTiredShowsTiredMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Tired emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Tired").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("A short break might help. I'll wait with you.", cut.Find(".speech").TextContent.Trim()));
  }

  [Fact]
  // Function in FeelingPicker.razor.cs Send(string emotion)
  public void SelectingBoredShowsBoredMessage()
  {
    // Register the clock and store needed by FeelingPicker.
    Services.AddSingleton<TimeProvider>(TimeProvider.System);
    Services.AddSingleton<RobotStore>();
    //Render the picker so the test can interact with it.
    var cut = Render<FeelingPicker>();
    
    // Select the Bored emotion.
    cut.FindAll("button").Single(button => button.TextContent.Trim() == "Bored").Click();

    // Check that the picker shows the message for the selected emotion.
    cut.WaitForAssertion(() => 
        Assert.Contains("Let's find something fun to do!", cut.Find(".speech").TextContent.Trim()));
  }
}
