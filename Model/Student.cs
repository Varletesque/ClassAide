namespace ClassAideApp.Model;

public record Student(String FirstName, String? MiddleName, String LastName, int ID=0)
{
    public override string ToString() => 
        string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName.Trim()}, {FirstName.Trim()}"
        : $"{LastName.Trim()}, {FirstName.Trim()} {LastName.Trim()[0]}";
}