using System.Windows.Markup;
using System.Xaml;
using Xunit;

namespace Wpf.Managed.Tests;

public sealed class SystemXamlTests
{
    [Fact]
    public void XamlServices_Parse_HydratesClrObjectGraph()
    {
        const string xaml = """
                            <SamplePanel xmlns="clr-namespace:Wpf.Managed.Tests;assembly=Wpf.Managed.Tests"
                                         Title="Hello XAML"
                                         Count="42">
                                <SampleItem Name="First" />
                                <SampleItem Name="Second" />
                            </SamplePanel>
                            """;

        var parsed = XamlServices.Parse(xaml);
        var panel = Assert.IsType<SamplePanel>(parsed);

        Assert.Equal("Hello XAML", panel.Title);
        Assert.Equal(42, panel.Count);
        Assert.Equal(2, panel.Items.Count);
        Assert.Equal("First", panel.Items[0].Name);
        Assert.Equal("Second", panel.Items[1].Name);
    }
}

[ContentProperty(nameof(Items))]
public sealed class SamplePanel
{
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
    public List<SampleItem> Items { get; } = [];
}

public sealed class SampleItem
{
    public string Name { get; set; } = string.Empty;
}