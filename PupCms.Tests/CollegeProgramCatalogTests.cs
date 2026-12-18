using PupCms.Web.Models;

namespace PupCms.Tests;

public class CollegeProgramCatalogTests
{
    [Test]
    public void GetPrograms_ReturnsOnlyProgramsForSelectedCollege()
    {
        var programs = CollegeProgramCatalog.GetPrograms("CCIS");

        Assert.AreEqual(new[] { "BSCS", "BSIT" }, programs.Select(program => program.Code));
        Assert.IsFalse(programs.Any(program => program.Code == "BSA"));
    }

    [TestCase("CCIS", "BSCS", true)]
    [TestCase("CCIS", "BSIT", true)]
    [TestCase("CCIS", "BSA", false)]
    [TestCase("COA", "BSCS", false)]
    [TestCase("CS", "BSBIO", true)]
    [TestCase("ITech", "DCET", true)]
    public void IsValid_EnforcesCollegeProgramPair(string college, string program, bool expected)
    {
        Assert.AreEqual(expected, CollegeProgramCatalog.IsValid(college, program));
    }
}
