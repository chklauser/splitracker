using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Splitracker.UI.Shared;

public sealed class ClipboardService
{
    readonly IJSRuntime jsRuntime;
    readonly ILogger<ClipboardService> log;

    public ClipboardService(IJSRuntime jsRuntime, ILogger<ClipboardService> log)
    {
        this.jsRuntime = jsRuntime;
        this.log = log;
    }

    /// <summary>
    /// Attempts to copy the text into the clipboard of the user.
    /// </summary>
    /// <returns><c>false</c> if the browser denied access to the clipboard.</returns>
    public async Task<bool> TryWriteTextAsync(string text)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
            return true;
        }
        catch (JSException e)
        {
            log.Log(LogLevel.Information, e, "Failed to write to the clipboard.");
            return false;
        }
    }
}
