using Xunit;
using Bunit;
using ESIR.Web.Components.Shared;

public class BreathingExerciseTests : BunitContext
{
    // [Fact] tells xUnit to find and run this method as a test.
    [Fact]
    // Function in BreathingExercise.razor.cs ChooseRounds(int n)
    public void BreathingExerciseTest() 
    {
      // bUnit renders the component; cut lets us inspect or interact with it; 
      // cut is a common abbreviation for "Component Under Test"
      var cut = Render<BreathingExercise>();
      // Click the button that sets the exercise to 5 rounds.
      cut.FindAll("button").Single(button => button.TextContent.Trim() == "5").Click();
      // Check that the 5-round button is marked as selected.
      Assert.Equal("true", cut.FindAll("button").Single(button => button.TextContent.Trim() == "5")
      .GetAttribute("aria-pressed"));
      Assert.NotEmpty(cut.FindAll("button"));
    }

    [Fact]
    // Function in BreathingExercise.razor.cs Choose(Pattern p)
    public void ChoosingBoxBreathingMarksItSelected() 
    {
        // Render the breathing exercise so the test can interact with it.
        var cut = Render<BreathingExercise>();
        
        // Find and click the Box breathing button.
        cut.FindAll("button").Single(button => button.TextContent.Contains("Box breathing")).Click();
        
        // Check that the Box breathing button is marked as selected.
        Assert.Equal("true", 
        cut.FindAll("button").Single(button => button.TextContent.Contains("Box breathing"))
        .GetAttribute("aria-pressed"));
    }
}
