namespace Taqnyat.AspNetCore.Sms.Configuration;

/// <summary>
/// How the <c>deleteId</c> is sent when cancelling. Taqnyat's documentation shows both forms; the JSON-body form
/// (their curl sample) is the default and the query-string form is available should the API require it.
/// </summary>
public enum CancelScheduledMode
{
    /// <summary><c>DELETE {CancelScheduled}</c> with <c>{"deleteId": 100}</c> as the JSON body.</summary>
    JsonBody = 0,

    /// <summary><c>DELETE {CancelScheduledQuery}?deleteId=100</c>.</summary>
    QueryString = 1,
}
