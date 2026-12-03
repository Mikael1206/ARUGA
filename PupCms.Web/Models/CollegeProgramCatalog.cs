namespace PupCms.Web.Models;

public sealed record ProgramOffering(string Code, string Name)
{
    public string DisplayName => Code == Name ? Name : $"{Name} ({Code})";
}

public sealed record CollegeOffering(string Code, string Name, IReadOnlyList<ProgramOffering> Programs)
{
    public string DisplayName => $"{Name} ({Code})";
}

/// <summary>College and program names/codes based on ProgramOffering.txt.</summary>
public static class CollegeProgramCatalog
{
    private static readonly IReadOnlyList<CollegeOffering> Offerings =
    [
        College("OUS", "Open University System",
            ("BSENTREP", "Bachelor of Science in Entrepreneurship"),
            ("BABR", "Bachelor of Arts in Broadcasting"),
            ("BSBAHRM", "Bachelor of Science in Business Administration major in Human Resource Management"),
            ("BSBAMM", "Bachelor of Science in Business Administration major in Marketing Management"),
            ("BSOA", "Bachelor of Science in Office Administration"),
            ("BSTM", "Bachelor of Science in Tourism Management"),
            ("BPA", "Bachelor of Public Administration")),
        College("COA", "College of Accountancy",
            ("BSA", "Bachelor of Science in Accountancy"),
            ("BSMA", "Bachelor of Science in Management Accounting")),
        College("CABDE", "College of Architecture, Design and the Built Environment",
            ("BS-ARCH", "Bachelor of Science in Architecture"),
            ("BSID", "Bachelor of Science in Interior Design"),
            ("BSEP", "Bachelor of Science in Environmental Planning")),
        College("CAL", "College of Arts and Letters",
            ("ABELS", "BA English Language Studies"),
            ("ABF", "BA Filipinology"),
            ("ABPHILO", "BA Philosophy"),
            ("ABTA", "Bachelor of Performing Arts major in Theater Arts")),
        College("CBA", "College of Business Administration",
            ("BSBA-MM", "Bachelor of Science in Business Administration major in Marketing Management"),
            ("BSBA-HRDM", "Bachelor of Science in Business Administration major in Human Resource Development Management"),
            ("BSBAFM", "Bachelor of Science in Business Administration Major in Financial Management"),
            ("BSEntrep", "Bachelor of Science in Entrepreneurship"),
            ("BSOA", "Bachelor of Science in Office Administration")),
        College("COC", "College of Communication",
            ("BAPR", "Bachelor in Advertising and Public Relation"),
            ("ABJ", "Bachelor of Arts in Journalism"),
            ("BA Broadcasting", "Bachelor of Arts on Broadcasting"),
            ("ABCR", "Bachelor of Arts in Communication Research")),
        College("CCIS", "College of Computer and Information Sciences",
            ("BSCS", "Bachelor of Science in Computer Science"),
            ("BSIT", "Bachelor of Science in Information Technology")),
        College("COED", "College of Education",
            ("Bachelor of Technology and Livelihood Education major in Home Economics", "Bachelor of Technology and Livelihood Education major in Home Economics"),
            ("Bachelor of Technology and Livelihood Education major in Industrial Arts", "Bachelor of Technology and Livelihood Education major in Industrial Arts"),
            ("Bachelor of Technology and Livelihood Education major in Information and Communication Technology", "Bachelor of Technology and Livelihood Education major in Information and Communication Technology"),
            ("BLIS", "Bachelor of Library and Information Science"),
            ("Bachelor of Secondary Education major in English", "Bachelor of Secondary Education major in English"),
            ("Bachelor of Secondary Education major in Mathematics", "Bachelor of Secondary Education major in Mathematics"),
            ("Bachelor of Secondary Education major in Science", "Bachelor of Secondary Education major in Science"),
            ("Bachelor of Secondary Education major in Filipino", "Bachelor of Secondary Education major in Filipino"),
            ("Bachelor of Secondary Education major in Social Studies", "Bachelor of Secondary Education major in Social Studies"),
            ("BEEd", "Bachelor of Elementary Education"),
            ("BECEd", "Bachelor of Early Childhood Education")),
        College("CE", "College of Engineering",
            ("BSCE", "Bachelor of Science in Civil Engineering"),
            ("BSCpE", "Bachelor of Science in Computer Engineering"),
            ("BSEE", "Bachelor of Science in Electrical Engineering"),
            ("BSECE", "Bachelor of Science in Electronics Engineering"),
            ("BSIE", "Bachelor of Science in Industrial Engineering"),
            ("BSME", "Bachelor of Science in Mechanical Engineering"),
            ("BSRE", "Bachelor of Science in Railway Engineering")),
        College("CHK", "College of Human Kinetics",
            ("BPE", "Bachelor of Physical Education"),
            ("BSESS", "Bachelor of Science in Exercises and Sports")),
        College("CPSPA", "College of Political Science and Public Administration",
            ("BAPS", "Bachelor of Arts in Political Science"),
            ("BAPE", "Bachelor of Arts in Political Economy"),
            ("BAIS", "Bachelor of Arts in International Studies"),
            ("BPA", "Bachelor of Public Administration")),
        College("CSSD", "College of Social Sciences and Development",
            ("ABS", "Bachelor of Arts in Sociology"),
            ("BSE", "Bachelor of Science in Economics"),
            ("BAH", "Bachelor of Arts in History"),
            ("BAPHS", "Bachelor of Arts in Philippine Studies"),
            ("BSPSY", "Bachelor of Science in Psychology"),
            ("BHS", "Bachelor in Human Services"),
            ("BSSW", "Bachelor of Science in Social Work")),
        College("CS", "College of Science",
            ("BSFT", "Bachelor of Science Food Technology"),
            ("BSAPMATH", "Bachelor of Science in Applied Mathematics"),
            ("BSBIO", "Bachelor of Science in Biology"),
            ("BSCHEM", "Bachelor of Science in Chemistry"),
            ("BSMATH", "Bachelor of Science in Mathematics"),
            ("BSND", "Bachelor of Science in Nutrition and Dietetics"),
            ("BSPHY", "Bachelor of Science in Physics"),
            ("BSSTAT", "Bachelor of Science in Statistics")),
        College("CTHTM", "College of Tourism, Hospitality and Transportation Management",
            ("BSHM", "Bachelor of Science in Hospitality Management"),
            ("BSTM", "Bachelor of Science in Tourism Management"),
            ("BSTRM", "Bachelor of Science in Transportation Management")),
        College("ITech", "Institute of Technology",
            ("DCET", "Diploma in Computer Engineering Technology"),
            ("DEET", "Diploma in Electrical Engineering Technology"),
            ("DECET", "Diploma in Electronics Engineering Technology"),
            ("DICT", "Diploma in Information Communication Technology"),
            ("DMET", "Diploma in Mechanical Engineering Technology"),
            ("DOMT", "Diploma in Office Management"))
    ];

    public static IReadOnlyList<CollegeOffering> Colleges => Offerings;

    public static IReadOnlyList<ProgramOffering> GetPrograms(string? college) =>
        Offerings.FirstOrDefault(item => item.Code == college)?.Programs ?? [];

    public static bool IsValid(string? college, string? program) =>
        college is not null
        && program is not null
        && GetPrograms(college).Any(item => item.Code == program);

    private static CollegeOffering College(string code, string name, params (string Code, string Name)[] programs) =>
        new(code, name, programs.Select(item => new ProgramOffering(item.Code, item.Name)).ToArray());
}
