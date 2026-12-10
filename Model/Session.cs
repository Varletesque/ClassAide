namespace ClassAideApp.Model;

public record Session(int CourseId, string Date, int ID = 0)
{
    public override string ToString() => Date;
}