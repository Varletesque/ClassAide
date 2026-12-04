namespace ClassAideApp.Model;

public record Student(String StudentNumber, String FirstName, String? MiddleName, String LastName, int ID=0)
{
    public override string ToString() => 
        string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName.Trim()}, {FirstName.Trim()}"
        : $"{LastName.Trim()}, {FirstName.Trim()} {MiddleName.Trim()[0]}";
}

public enum StudentOutcome {NewStudentAdded, ExistingStudentAdded, AlreadyAdded}

public record StudentResult(Student Student, StudentOutcome Outcome);