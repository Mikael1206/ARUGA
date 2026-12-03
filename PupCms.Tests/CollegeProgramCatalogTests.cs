using PupCms.Web.Models;

namespace PupCms.Tests;

public class CollegeProgramCatalogTests
{
    [Fact]
    public void GetPrograms_ReturnsOnlyProgramsForSelectedCollege()
    {
        var programs = CollegeProgramCatalog.GetPrograms("CCIS");

        Assert.Equal(new[] { "BSCS", "BSIT" }, programs.Select(program => program.Code));
        Assert.DoesNotContain(programs, program => program.Code == "BSA");
    }

    [Theory]
    [InlineData("CCIS", "BSCS", true)]
    [InlineData("CCIS", "BSIT", true)]
    [InlineData("CCIS", "BSA", false)]
    [InlineData("COA", "BSCS", false)]
    [InlineData("CS", "BSBIO", true)]
    [InlineData("ITech", "DCET", true)]
    public void IsValid_EnforcesCollegeProgramPair(string college, string program, bool expected)
    {
        Assert.Equal(expected, CollegeProgramCatalog.IsValid(college, program));
    }
}
