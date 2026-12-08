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
}
