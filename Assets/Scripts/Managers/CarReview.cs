using System;

[Serializable]
public class CarReview
{
    public string authorName;
    public int rating;        // 1..5
    public string text;
    public int month;
    public int year;
    public string carName;

    public string DateLabel => $"{month:00}/{year}";

    public bool companyResponded;
    public int responseIndex = -1;
}
