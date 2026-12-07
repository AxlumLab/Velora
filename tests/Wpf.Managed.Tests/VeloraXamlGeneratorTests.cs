using System.Collections.Immutable;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Velora;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Velora.Xaml.Generator;
using Xunit;

namespace Wpf.Managed.Tests;

public sealed class VeloraXamlGeneratorTests
{
    [Fact]
    public void CompiledBinding_OneWay_TwoWay_And_Command_SyncWithoutReflection()
    {
        var vm = new TestVm();
        var tb = new TextBlock { DataContext = vm };
        var input = new TextBox { DataContext = vm };
        var check = new CheckBox { DataContext = vm };
        var btn = new Button { DataContext = vm };

        CompiledBinding.BindOneWay<TestVm, object?>(tb, TextBlock.TextProperty, x => x.Name, nameof(TestVm.Name));
        CompiledBinding.BindTwoWay<TestVm, string>(input, TextBox.TextProperty, x => x.Name, (x, v) => x.Name = v,
            nameof(TestVm.Name));
        CompiledBinding.BindTwoWay<TestVm, bool?>(check, CheckBox.IsCheckedProperty, x => x.Flag, (x, v) => x.Flag = v,
            nameof(TestVm.Flag));
        CompiledBinding.BindCommand<TestVm>(btn, x => x.RunCommand, nameof(TestVm.RunCommand));

        Assert.Equal("Initial", tb.Text);
        Assert.Equal("Initial", input.Text);
        Assert.False(check.IsChecked);

        input.Text = "Updated";
        Assert.Equal("Updated", vm.Name);
        Assert.Equal("Updated", tb.Text);

        check.IsChecked = true;
        Assert.True(vm.Flag);

        btn.Command?.Execute(null);
        Assert.Equal(1, vm.CommandCount);
    }

    [Fact]
    public void Generator_EmitsInitializeComponent_NamedFields_And_CompiledBindings()
    {
        const string xaml = """
                            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                    xmlns:vm="clr-namespace:DemoApp"
                                    x:Class="DemoApp.MainWindow"
                                    x:DataType="vm:MainVm"
                                    Width="400" Height="300">
                                <StackPanel Orientation="Vertical" Margin="8,12">
                                    <TextBlock x:Name="TitleLabel" Text="{Binding Header}" />
                                    <Button x:Name="OkBtn" Content="确定" Command="{Binding SubmitCommand}" />
                                </StackPanel>
                            </Window>
                            """;

        var compilation = CSharpCompilation.Create(
            "GenTest",
            references: new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(new VeloraXamlSourceGenerator())
            .AddAdditionalTexts(
                ImmutableArray.Create<AdditionalText>(new InMemoryAdditionalText("MainWindow.xaml", xaml)));

        driver = driver.RunGenerators(compilation);
        var result = driver.GetRunResult();

        Assert.Empty(result.Diagnostics);
        Assert.Single(result.GeneratedTrees);

        var generated = result.GeneratedTrees[0].GetText().ToString();
        Assert.Contains("partial class MainWindow", generated);
        Assert.Contains("private global::System.Windows.Controls.TextBlock TitleLabel = null!;", generated);
        Assert.Contains("private global::System.Windows.Controls.Button OkBtn = null!;", generated);
        Assert.Contains("public void InitializeComponent()", generated);
        Assert.Contains("CompiledBinding.BindOneWay<global::DemoApp.MainVm, object?>", generated);
        Assert.Contains("CompiledBinding.BindCommand<global::DemoApp.MainVm>", generated);
    }

    [Fact]
    public void Generator_ReportsVelora001_OnMalformedXml_And_Velora003_OnMissingStaticResource()
    {
        const string badXml =
            "<Window x:Class=\"DemoApp.Bad\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"><TextBlock></Window>";
        const string missingResXml = """
                                     <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                             x:Class="DemoApp.MissingRes"
                                             Background="{StaticResource DoesNotExist}" />
                                     """;

        var compilation = CSharpCompilation.Create("DiagTest");

        var badDriver = CSharpGeneratorDriver.Create(new VeloraXamlSourceGenerator())
            .AddAdditionalTexts(ImmutableArray.Create<AdditionalText>(new InMemoryAdditionalText("Bad.xaml", badXml)));
        var badResult = badDriver.RunGenerators(compilation).GetRunResult();
        Assert.Contains(badResult.Diagnostics, d => d.Id == "VELORA001" && d.Severity == DiagnosticSeverity.Error);

        var resDriver = CSharpGeneratorDriver.Create(new VeloraXamlSourceGenerator())
            .AddAdditionalTexts(
                ImmutableArray.Create<AdditionalText>(new InMemoryAdditionalText("MissingRes.xaml", missingResXml)));
        var resResult = resDriver.RunGenerators(compilation).GetRunResult();
        Assert.Contains(resResult.Diagnostics, d => d.Id == "VELORA003" && d.Severity == DiagnosticSeverity.Warning);
    }

    private sealed class TestCommand : ICommand
    {
        private readonly Action _execute;

        public TestCommand(Action execute)
        {
            _execute = execute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter)
        {
            return true;
        }

        public void Execute(object? parameter)
        {
            _execute();
        }
    }

    private sealed class TestVm : INotifyPropertyChanged
    {
        private bool? _flag = false;
        private string _name = "Initial";

        public TestVm()
        {
            RunCommand = new TestCommand(() => CommandCount++);
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool? Flag
        {
            get => _flag;
            set
            {
                if (_flag != value)
                {
                    _flag = value;
                    OnPropertyChanged();
                }
            }
        }

        public int CommandCount { get; private set; }
        public ICommand RunCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    private sealed class InMemoryAdditionalText : AdditionalText
    {
        private readonly SourceText _text;

        public InMemoryAdditionalText(string path, string content)
        {
            Path = path;
            _text = SourceText.From(content);
        }

        public override string Path { get; }

        public override SourceText? GetText(CancellationToken cancellationToken = default)
        {
            return _text;
        }
    }
}
