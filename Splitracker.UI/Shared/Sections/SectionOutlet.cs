namespace Splitracker.UI.Shared.Sections;

using Microsoft.AspNetCore.Components;
using System;
using System.Threading.Tasks;

public class SectionOutlet : IComponent, IDisposable
{
    static readonly RenderFragment EmptyRenderFragment = _ => { };
    string subscribedName = null!;
    SectionRegistry registry = null!;
    Action<RenderFragment?> onChangeCallback = null!;

    [Parameter]
    [EditorRequired]
    public required string Name { get; set; }

    public void Attach(RenderHandle renderHandle)
    {
        onChangeCallback = content => renderHandle.Render(content ?? EmptyRenderFragment);
        registry = SectionRegistry.GetRegistry(renderHandle);
    }

    public Task SetParametersAsync(ParameterView parameters)
    {
        parameters.SetParameterProperties(this);
        if (Name == null)
        {
            throw new ArgumentException("Parameter Name is required.");
        }

        if (Name != subscribedName)
        {
            registry.Unsubscribe(subscribedName, onChangeCallback);
            registry.Subscribe(Name, onChangeCallback);
            subscribedName = Name;
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        registry?.Unsubscribe(subscribedName, onChangeCallback);
    }
}