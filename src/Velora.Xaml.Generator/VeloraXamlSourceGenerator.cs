using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Velora.Xaml.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class VeloraXamlSourceGenerator : IIncrementalGenerator
{
    private const string Xaml2006Ns = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly DiagnosticDescriptor DiagXmlParseError = new(
        "VELORA001",
        "XAML XML parse error",
        "Failed to parse XAML '{0}': {1}",
        "Velora.Xaml",
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor DiagUnsupportedConstruct = new(
        "VELORA002",
        "Unsupported XAML construct",
        "Unsupported XAML construct in '{0}': {1}",
        "Velora.Xaml",
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor DiagMissingResource = new(
        "VELORA003",
        "StaticResource not found",
        "StaticResource '{0}' was not found in local resources",
        "Velora.Xaml",
        DiagnosticSeverity.Warning,
        true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var xamlFiles = context.AdditionalTextsProvider
            .Where(static file => file.Path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase));

        var withOptionsAndCompilation = xamlFiles
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Combine(context.CompilationProvider);

        context.RegisterSourceOutput(withOptionsAndCompilation, static (spc, tuple) =>
        {
            var ((file, configProvider), compilation) = tuple;
            var sourceText = file.GetText(spc.CancellationToken);
            if (sourceText is null) return;

            var xml = sourceText.ToString();
            XDocument doc;
            try
            {
                doc = XDocument.Parse(xml, LoadOptions.SetLineInfo);
            }
            catch (Exception ex)
            {
                spc.ReportDiagnostic(Diagnostic.Create(DiagXmlParseError, CreateLocation(file.Path, ex),
                    Path.GetFileName(file.Path), ex.Message));
                return;
            }

            var root = doc.Root;
            if (root is null) return;

            var xClassAttr = root.Attribute(XName.Get("Class", Xaml2006Ns));
            if (xClassAttr is null || string.IsNullOrWhiteSpace(xClassAttr.Value)) return;

            var fullClassName = xClassAttr.Value.Trim();
            var lastDot = fullClassName.LastIndexOf('.');
            var ns = lastDot > 0 ? fullClassName.Substring(0, lastDot) : null;
            var className = lastDot > 0 ? fullClassName.Substring(lastDot + 1) : fullClassName;

            var isRuntimeMode =
                configProvider.GlobalOptions.TryGetValue("build_property.VeloraRuntimeXaml", out var runtimeProp) &&
                string.Equals(runtimeProp, "true", StringComparison.OrdinalIgnoreCase);

            if (isRuntimeMode)
            {
                configProvider.GlobalOptions.TryGetValue("build_property.MSBuildProjectDirectory", out var projectDir);
                configProvider.GlobalOptions.TryGetValue("build_property.AssemblyName", out var assemblyName);
                var generated = EmitRuntimeCodeBehind(
                    file.Path,
                    projectDir,
                    assemblyName ?? compilation.AssemblyName ?? "App",
                    ns,
                    className,
                    root,
                    compilation);
                spc.AddSource($"{fullClassName}.g.cs", SourceText.From(generated, Encoding.UTF8));
                return;
            }

            var emitter = new XamlEmitter(file.Path, spc);
            var generatedAot = emitter.Emit(ns, className, root);
            spc.AddSource($"{fullClassName}.g.cs", SourceText.From(generatedAot, Encoding.UTF8));
        });
    }

    private static string EmitRuntimeCodeBehind(
        string filePath,
        string? projectDir,
        string assemblyName,
        string? ns,
        string className,
        XElement root,
        Compilation compilation)
    {
        var xmlNsToClrNs = BuildXmlnsMap(compilation, root);
        var rootBaseType = ResolveElementType(root, xmlNsToClrNs, compilation) ?? "global::System.Object";

        var relPath = filePath.Replace('\\', '/');
        if (!string.IsNullOrEmpty(projectDir))
        {
            var normProj = projectDir!.Replace('\\', '/').TrimEnd('/') + "/";
            if (relPath.StartsWith(normProj, StringComparison.OrdinalIgnoreCase))
            {
                relPath = relPath.Substring(normProj.Length);
            }
        }
        relPath = relPath.TrimStart('/');

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        var namedFields = new List<(string FieldName, string ClrType, bool IsSelf)>();

        foreach (var el in root.DescendantsAndSelf())
        {
            var xNameAttr = el.Attribute(XName.Get("Name", Xaml2006Ns)) ?? el.Attribute("Name");
            if (xNameAttr is null || string.IsNullOrWhiteSpace(xNameAttr.Value))
                continue;

            var fieldName = xNameAttr.Value.Trim();
            if (!seenNames.Add(fieldName))
                continue;

            var fieldType = ResolveElementType(el, xmlNsToClrNs, compilation) ?? "global::System.Windows.FrameworkElement";
            namedFields.Add((fieldName, fieldType, ReferenceEquals(el, root)));
        }

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        if (!string.IsNullOrEmpty(ns))
        {
            sb.Append("namespace ").Append(ns).AppendLine(";");
            sb.AppendLine();
        }

        sb.Append("partial class ").Append(className).Append(" : ").AppendLine(rootBaseType);
        sb.AppendLine("{");

        foreach (var (fieldName, clrType, _) in namedFields)
        {
            sb.Append("    internal ").Append(clrType).Append(' ').Append(fieldName).AppendLine(" = null!;");
        }

        if (namedFields.Count > 0) sb.AppendLine();

        sb.AppendLine("    private bool _contentLoaded;");
        sb.AppendLine();
        sb.AppendLine("    public void InitializeComponent()");
        sb.AppendLine("    {");
        sb.AppendLine("        if (_contentLoaded)");
        sb.AppendLine("        {");
        sb.AppendLine("            return;");
        sb.AppendLine("        }");
        sb.AppendLine();
        sb.AppendLine("        _contentLoaded = true;");
        sb.Append("        var resourceLocator = new global::System.Uri(\"/")
            .Append(EscapeCSharpString(assemblyName))
            .Append(";component/")
            .Append(EscapeCSharpString(relPath))
            .AppendLine("\", global::System.UriKind.Relative);");
        sb.AppendLine("        global::System.Windows.Application.LoadComponent(this, resourceLocator);");

        if (namedFields.Count > 0)
        {
            sb.AppendLine("        var __depObj = (object)this as global::System.Windows.DependencyObject;");
            sb.AppendLine("        var __scope = __depObj != null ? global::System.Windows.NameScope.GetNameScope(__depObj) : null;");
            foreach (var (fieldName, clrType, isSelf) in namedFields)
            {
                if (isSelf)
                {
                    sb.Append("        this.").Append(fieldName).AppendLine(" = this;");
                }
                else
                {
                    var escapedName = EscapeCSharpString(fieldName);
                    sb.Append("        this.").Append(fieldName).Append(" = ((__scope?.FindName(\"").Append(escapedName).Append("\") as ").Append(clrType).Append(')')
                        .Append(" ?? (((object)this as global::System.Windows.FrameworkElement)?.FindName(\"").Append(escapedName).Append("\") as ").Append(clrType).Append(')')
                        .Append(" ?? (__depObj != null ? global::System.Windows.LogicalTreeHelper.FindLogicalNode(__depObj, \"").Append(escapedName).Append("\") as ").Append(clrType).Append(" : null))!;")
                        .AppendLine();
                }
            }
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static Dictionary<string, List<string>> BuildXmlnsMap(Compilation compilation, XElement root)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        void AddMapping(string xmlNs, string clrNs)
        {
            if (!map.TryGetValue(xmlNs, out var list))
            {
                list = [];
                map[xmlNs] = list;
            }
            if (!list.Contains(clrNs))
                list.Add(clrNs);
        }

        void ScanAssembly(IAssemblySymbol asm)
        {
            foreach (var attr in asm.GetAttributes())
            {
                if (attr.AttributeClass?.ToDisplayString() == "System.Windows.Markup.XmlnsDefinitionAttribute" &&
                    attr.ConstructorArguments.Length >= 2 &&
                    attr.ConstructorArguments[0].Value is string xNs &&
                    attr.ConstructorArguments[1].Value is string cNs)
                {
                    AddMapping(xNs, cNs);
                }
            }
        }

        ScanAssembly(compilation.Assembly);
        foreach (var refAsm in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            ScanAssembly(refAsm);
        }

        foreach (var el in root.DescendantsAndSelf())
        {
            foreach (var attr in el.Attributes())
            {
                if (!attr.IsNamespaceDeclaration) continue;
                var val = attr.Value;
                if (val.StartsWith("clr-namespace:", StringComparison.Ordinal))
                {
                    var rest = val.Substring("clr-namespace:".Length);
                    var semi = rest.IndexOf(';');
                    var clrNs = (semi >= 0 ? rest.Substring(0, semi) : rest).Trim();
                    AddMapping(val, clrNs);
                }
                else if (val.StartsWith("using:", StringComparison.Ordinal))
                {
                    AddMapping(val, val.Substring("using:".Length).Trim());
                }
            }
        }

        // Standard fallbacks if attributes weren't discovered cleanly.
        AddMapping(PresentationNs, "System.Windows");
        AddMapping(PresentationNs, "System.Windows.Controls");
        AddMapping(PresentationNs, "System.Windows.Controls.Primitives");
        AddMapping(PresentationNs, "System.Windows.Shapes");
        return map;
    }

    private static string? ResolveElementType(
        XElement el,
        Dictionary<string, List<string>> xmlNsToClrNs,
        Compilation compilation)
    {
        var xmlNs = el.Name.NamespaceName;
        var typeName = el.Name.LocalName;
        if (typeName.Contains('.')) return null;

        if (xmlNsToClrNs.TryGetValue(xmlNs, out var clrNamespaces))
        {
            foreach (var clrNs in clrNamespaces)
            {
                var metadataName = string.IsNullOrEmpty(clrNs) ? typeName : $"{clrNs}.{typeName}";
                var sym = compilation.GetTypeByMetadataName(metadataName);
                if (sym is not null)
                {
                    return sym.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                }
            }
        }

        return null;
    }

    private static string EscapeCSharpString(string s)
    {
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private static Location CreateLocation(string filePath, Exception ex)
    {
        if (ex is XmlException xmlEx && xmlEx.LineNumber > 0)
        {
            var pos = new LinePosition(Math.Max(0, xmlEx.LineNumber - 1), Math.Max(0, xmlEx.LinePosition - 1));
            return Location.Create(filePath, default, new LinePositionSpan(pos, pos));
        }

        return Location.Create(filePath, default, default);
    }

    private sealed class XamlEmitter
    {
        private readonly StringBuilder _body = new();
        private readonly Dictionary<string, string> _clrNamespaces = new(StringComparer.Ordinal);
        private readonly string _filePath;
        private readonly List<(string Name, string ClrType)> _namedFields = new();
        private readonly Dictionary<string, string> _resources = new(StringComparer.Ordinal);
        private readonly SourceProductionContext _spc;
        private int _varCounter;

        public XamlEmitter(string filePath, SourceProductionContext spc)
        {
            _filePath = filePath;
            _spc = spc;
        }

        public string Emit(string? ns, string className, XElement root)
        {
            CollectXmlns(root);
            var rootDataType = ResolveDataType(root, null);

            EmitElement("this", root, true, rootDataType);

            var sb = new StringBuilder();
            sb.AppendLine("// <auto-generated/>");
            sb.AppendLine("#nullable enable");
            sb.AppendLine();
            if (!string.IsNullOrEmpty(ns))
            {
                sb.Append("namespace ").Append(ns).AppendLine(";");
                sb.AppendLine();
            }

            sb.Append("partial class ").AppendLine(className);
            sb.AppendLine("{");

            foreach (var (fieldName, clrType) in _namedFields)
                sb.Append("    private ").Append(clrType).Append(' ').Append(fieldName).AppendLine(" = null!;");

            if (_namedFields.Count > 0) sb.AppendLine();

            sb.AppendLine("    private bool _contentLoaded;");
            sb.AppendLine();
            sb.AppendLine("    public void InitializeComponent()");
            sb.AppendLine("    {");
            sb.AppendLine("        if (_contentLoaded)");
            sb.AppendLine("        {");
            sb.AppendLine("            return;");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        _contentLoaded = true;");
            sb.Append(_body);
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private void CollectXmlns(XElement root)
        {
            foreach (var attr in root.Attributes())
                if (attr.IsNamespaceDeclaration && attr.Name.NamespaceName == XNamespace.Xmlns.NamespaceName)
                {
                    var prefix = attr.Name.LocalName;
                    var val = attr.Value;
                    if (val.StartsWith("clr-namespace:", StringComparison.Ordinal))
                    {
                        var rest = val.Substring("clr-namespace:".Length);
                        var semi = rest.IndexOf(';');
                        var clrNs = semi >= 0 ? rest.Substring(0, semi) : rest;
                        _clrNamespaces[prefix] = clrNs.Trim();
                    }
                    else if (val.StartsWith("using:", StringComparison.Ordinal))
                    {
                        _clrNamespaces[prefix] = val.Substring("using:".Length).Trim();
                    }
                }
        }

        private string? ResolveDataType(XElement el, string? inherited)
        {
            var attr = el.Attribute(XName.Get("DataType", Xaml2006Ns));
            if (attr is null || string.IsNullOrWhiteSpace(attr.Value)) return inherited;

            return ResolveClrTypeName(attr.Value.Trim());
        }

        private string EmitElement(string varName, XElement el, bool isRoot, string? currentDataType)
        {
            var clrType = ResolveElementClrType(el);

            if (!isRoot)
                _body.Append("        var ").Append(varName).Append(" = new ").Append(clrType).AppendLine("();");

            var xNameAttr = el.Attribute(XName.Get("Name", Xaml2006Ns)) ?? el.Attribute("Name");
            if (xNameAttr is not null && !string.IsNullOrWhiteSpace(xNameAttr.Value))
            {
                var fieldName = xNameAttr.Value.Trim();
                _namedFields.Add((fieldName, clrType));
                _body.Append("        this.").Append(fieldName).Append(" = ").Append(varName).AppendLine(";");
            }

            var effectiveDataType = ResolveDataType(el, currentDataType);

            // Process <Element.Resources> first so StaticResource works on attributes
            foreach (var child in el.Elements())
                if (child.Name.LocalName == el.Name.LocalName + ".Resources")
                    EmitResources(varName, child);

            foreach (var attr in el.Attributes())
            {
                if (attr.IsNamespaceDeclaration) continue;

                if (attr.Name.NamespaceName == Xaml2006Ns) continue;

                var propName = attr.Name.LocalName;
                var value = attr.Value;

                if (propName.Contains('.'))
                {
                    EmitAttachedProperty(varName, propName, value);
                    continue;
                }

                if (IsEventName(propName))
                {
                    _body.Append("        ").Append(varName).Append('.').Append(propName).Append(" += ")
                        .Append(value.Trim()).AppendLine(";");
                    continue;
                }

                EmitPropertyAssignment(varName, clrType, propName, value, effectiveDataType, attr);
            }

            // Process property elements & child elements
            foreach (var child in el.Elements())
            {
                var local = child.Name.LocalName;
                if (local == el.Name.LocalName + ".Resources") continue;

                if (local == el.Name.LocalName + ".RowDefinitions")
                {
                    foreach (var rowEl in child.Elements())
                    {
                        var rowVar = NextVar("row");
                        _body.Append("        var ").Append(rowVar)
                            .AppendLine(" = new global::System.Windows.Controls.RowDefinition();");
                        var h = rowEl.Attribute("Height");
                        if (h is not null)
                            _body.Append("        ").Append(rowVar).Append(".Height = ")
                                .Append(FormatGridLength(h.Value)).AppendLine(";");
                        _body.Append("        ").Append(varName).Append(".RowDefinitions.Add(").Append(rowVar)
                            .AppendLine(");");
                    }

                    continue;
                }

                if (local == el.Name.LocalName + ".ColumnDefinitions")
                {
                    foreach (var colEl in child.Elements())
                    {
                        var colVar = NextVar("col");
                        _body.Append("        var ").Append(colVar)
                            .AppendLine(" = new global::System.Windows.Controls.ColumnDefinition();");
                        var w = colEl.Attribute("Width");
                        if (w is not null)
                            _body.Append("        ").Append(colVar).Append(".Width = ")
                                .Append(FormatGridLength(w.Value)).AppendLine(";");
                        _body.Append("        ").Append(varName).Append(".ColumnDefinitions.Add(").Append(colVar)
                            .AppendLine(");");
                    }

                    continue;
                }

                if (local.StartsWith(el.Name.LocalName + ".", StringComparison.Ordinal))
                {
                    var prop = local.Substring(el.Name.LocalName.Length + 1);
                    var inner = child.Elements().FirstOrDefault();
                    if (inner is not null)
                    {
                        var innerVar = NextVar("el");
                        EmitElement(innerVar, inner, false, effectiveDataType);
                        _body.Append("        ").Append(varName).Append('.').Append(prop).Append(" = ").Append(innerVar)
                            .AppendLine(";");
                    }

                    continue;
                }

                var childVar = NextVar("el");
                EmitElement(childVar, child, false, effectiveDataType);
                EmitAddChild(varName, el.Name.LocalName, childVar);
            }

            // Text content inside <TextBlock>Hello</TextBlock> or <Button>Click</Button>
            if (!el.HasElements && !string.IsNullOrEmpty(el.Value))
            {
                var trimmed = el.Value.Trim();
                if (el.Name.LocalName == "TextBlock")
                    _body.Append("        ").Append(varName).Append(".Text = ").Append(FormatStringLiteral(trimmed))
                        .AppendLine(";");
                else if (IsContentControl(el.Name.LocalName) && el.Attribute("Content") is null)
                    _body.Append("        ").Append(varName).Append(".Content = ").Append(FormatStringLiteral(trimmed))
                        .AppendLine(";");
            }

            return varName;
        }

        private void EmitResources(string ownerVar, XElement resourcesEl)
        {
            foreach (var res in resourcesEl.Elements())
            {
                var local = res.Name.LocalName;
                var key = res.Attribute(XName.Get("Key", Xaml2006Ns))?.Value;

                if (local == "SolidColorBrush")
                {
                    var colorVal = res.Attribute("Color")?.Value ?? "#000000";
                    var resVar = NextVar("res");
                    _body.Append("        var ").Append(resVar).Append(" = ").Append(FormatBrush(colorVal))
                        .AppendLine(";");
                    if (!string.IsNullOrEmpty(key))
                    {
                        _resources[key!] = resVar;
                        _body.Append("        ").Append(ownerVar).Append(".Resources[")
                            .Append(FormatStringLiteral(key!)).Append("] = ").Append(resVar).AppendLine(";");
                    }
                }
                else if (local == "Style")
                {
                    var targetTypeRaw = res.Attribute("TargetType")?.Value;
                    if (string.IsNullOrWhiteSpace(targetTypeRaw)) continue;

                    var targetClr = ResolveClrTypeName(targetTypeRaw!.Trim());
                    var styleVar = NextVar("style");
                    _body.Append("        var ").Append(styleVar).Append(" = new global::System.Windows.Style(typeof(")
                        .Append(targetClr).AppendLine("));");

                    foreach (var setterEl in res.Elements())
                        if (setterEl.Name.LocalName == "Setter")
                        {
                            var prop = setterEl.Attribute("Property")?.Value;
                            var val = setterEl.Attribute("Value")?.Value;
                            if (!string.IsNullOrEmpty(prop) && val is not null)
                            {
                                var dpExpr = ResolveDependencyPropertyExpr(targetClr, prop!);
                                var valExpr = FormatPropertyValue(prop!, val);
                                _body.Append("        ").Append(styleVar)
                                    .Append(".Setters.Add(new global::System.Windows.Setter(")
                                    .Append(dpExpr).Append(", ").Append(valExpr).AppendLine("));");
                            }
                        }

                    if (!string.IsNullOrEmpty(key))
                    {
                        _resources[key!] = styleVar;
                        _body.Append("        ").Append(ownerVar).Append(".Resources[")
                            .Append(FormatStringLiteral(key!)).Append("] = ").Append(styleVar).AppendLine(";");
                    }
                    else
                    {
                        _body.Append("        ").Append(ownerVar).Append(".Resources[typeof(").Append(targetClr)
                            .Append(")] = ").Append(styleVar).AppendLine(";");
                    }
                }
            }
        }

        private void EmitAttachedProperty(string varName, string propName, string value)
        {
            switch (propName)
            {
                case "Grid.Row":
                    _body.Append("        global::System.Windows.Controls.Grid.SetRow(").Append(varName).Append(", ")
                        .Append(int.Parse(value, CultureInfo.InvariantCulture)).AppendLine(");");
                    break;
                case "Grid.Column":
                    _body.Append("        global::System.Windows.Controls.Grid.SetColumn(").Append(varName).Append(", ")
                        .Append(int.Parse(value, CultureInfo.InvariantCulture)).AppendLine(");");
                    break;
                case "Grid.RowSpan":
                    _body.Append("        global::System.Windows.Controls.Grid.SetRowSpan(").Append(varName)
                        .Append(", ").Append(int.Parse(value, CultureInfo.InvariantCulture)).AppendLine(");");
                    break;
                case "Grid.ColumnSpan":
                    _body.Append("        global::System.Windows.Controls.Grid.SetColumnSpan(").Append(varName)
                        .Append(", ").Append(int.Parse(value, CultureInfo.InvariantCulture)).AppendLine(");");
                    break;
                case "DockPanel.Dock":
                    _body.Append("        global::System.Windows.Controls.DockPanel.SetDock(").Append(varName)
                        .Append(", global::System.Windows.Controls.Dock.").Append(value.Trim()).AppendLine(");");
                    break;
                case "Canvas.Left":
                    _body.Append("        global::System.Windows.Controls.Canvas.SetLeft(").Append(varName).Append(", ")
                        .Append(FormatDouble(value)).AppendLine(");");
                    break;
                case "Canvas.Top":
                    _body.Append("        global::System.Windows.Controls.Canvas.SetTop(").Append(varName).Append(", ")
                        .Append(FormatDouble(value)).AppendLine(");");
                    break;
            }
        }

        private void EmitPropertyAssignment(string varName, string clrType, string propName, string value,
            string? dataType, XAttribute attr)
        {
            var trimmed = value.Trim();

            if (trimmed.StartsWith("{StaticResource ", StringComparison.Ordinal) &&
                trimmed.EndsWith("}", StringComparison.Ordinal))
            {
                var key = trimmed.Substring("{StaticResource ".Length, trimmed.Length - "{StaticResource ".Length - 1)
                    .Trim();
                if (_resources.TryGetValue(key, out var resVar))
                    _body.Append("        ").Append(varName).Append('.').Append(propName).Append(" = ").Append(resVar)
                        .AppendLine(";");
                else
                    ReportDiagnostic(DiagMissingResource, attr, key);
                return;
            }

            if (trimmed.StartsWith("{Binding", StringComparison.Ordinal) &&
                trimmed.EndsWith("}", StringComparison.Ordinal))
            {
                EmitBinding(varName, clrType, propName, trimmed, dataType);
                return;
            }

            var formatted = FormatPropertyValue(propName, trimmed);
            _body.Append("        ").Append(varName).Append('.').Append(propName).Append(" = ").Append(formatted)
                .AppendLine(";");
        }

        private void EmitBinding(string varName, string clrType, string propName, string markup, string? dataType)
        {
            var inner = markup.Substring("{Binding".Length, markup.Length - "{Binding".Length - 1).Trim();
            var path = string.Empty;
            string? mode = null;
            string? updateSourceTrigger = null;

            if (!string.IsNullOrEmpty(inner))
            {
                var parts = inner.Split(',');
                for (var i = 0; i < parts.Length; i++)
                {
                    var part = parts[i].Trim();
                    var eq = part.IndexOf('=');
                    if (eq < 0)
                    {
                        if (i == 0) path = part;
                    }
                    else
                    {
                        var k = part.Substring(0, eq).Trim();
                        var v = part.Substring(eq + 1).Trim();
                        if (k == "Path") path = v;
                        else if (k == "Mode") mode = v;
                        else if (k == "UpdateSourceTrigger") updateSourceTrigger = v;
                    }
                }
            }

            var dpExpr = ResolveDependencyPropertyExpr(clrType, propName);

            if (!string.IsNullOrEmpty(dataType) && !string.IsNullOrEmpty(path) && !path.Contains("."))
            {
                if (propName == "Command")
                {
                    _body.Append("        global::System.Windows.Velora.CompiledBinding.BindCommand<").Append(dataType)
                        .Append(">(")
                        .Append(varName).Append(", vm => vm.").Append(path).Append(", ")
                        .Append(FormatStringLiteral(path)).AppendLine(");");
                    return;
                }

                var isTwoWay = string.Equals(mode, "TwoWay", StringComparison.Ordinal) ||
                               (mode is null && ((propName == "Text" &&
                                                  clrType.EndsWith(".TextBox", StringComparison.Ordinal)) ||
                                                 propName == "IsChecked" ||
                                                 propName == "Value"));

                if (isTwoWay)
                {
                    var valueType = propName == "IsChecked" ? "bool?" : propName == "Value" ? "double" : "string";
                    _body.Append("        global::System.Windows.Velora.CompiledBinding.BindTwoWay<").Append(dataType)
                        .Append(", ").Append(valueType).Append(">(")
                        .Append(varName).Append(", ").Append(dpExpr)
                        .Append(", vm => vm.").Append(path)
                        .Append(", (vm, v) => vm.").Append(path).Append(" = v")
                        .Append(", ").Append(FormatStringLiteral(path)).AppendLine(");");
                    return;
                }

                _body.Append("        global::System.Windows.Velora.CompiledBinding.BindOneWay<").Append(dataType)
                    .Append(", object?>(")
                    .Append(varName).Append(", ").Append(dpExpr)
                    .Append(", vm => vm.").Append(path)
                    .Append(", ").Append(FormatStringLiteral(path)).AppendLine(");");
                return;
            }

            var bindingVar = NextVar("binding");
            _body.Append("        var ").Append(bindingVar).Append(" = new global::System.Windows.Data.Binding(")
                .Append(FormatStringLiteral(path)).AppendLine(");");
            if (mode is not null)
                _body.Append("        ").Append(bindingVar).Append(".Mode = global::System.Windows.Data.BindingMode.")
                    .Append(mode).AppendLine(";");
            if (updateSourceTrigger is not null)
                _body.Append("        ").Append(bindingVar)
                    .Append(".UpdateSourceTrigger = global::System.Windows.Data.UpdateSourceTrigger.")
                    .Append(updateSourceTrigger).AppendLine(";");
            _body.Append("        ").Append(varName).Append(".SetBinding(").Append(dpExpr).Append(", ")
                .Append(bindingVar).AppendLine(");");
        }

        private void EmitAddChild(string parentVar, string parentLocalName, string childVar)
        {
            switch (parentLocalName)
            {
                case "Grid":
                case "StackPanel":
                case "DockPanel":
                case "Canvas":
                    _body.Append("        ").Append(parentVar).Append(".Children.Add(").Append(childVar)
                        .AppendLine(");");
                    break;
                case "Border":
                    _body.Append("        ").Append(parentVar).Append(".Child = ").Append(childVar).AppendLine(";");
                    break;
                case "ListBox":
                case "ComboBox":
                    _body.Append("        ").Append(parentVar).Append(".Items.Add(").Append(childVar).AppendLine(");");
                    break;
                default:
                    _body.Append("        ").Append(parentVar).Append(".Content = ").Append(childVar).AppendLine(";");
                    break;
            }
        }

        private string ResolveElementClrType(XElement el)
        {
            if (el.Name.NamespaceName == PresentationNs || string.IsNullOrEmpty(el.Name.NamespaceName))
                return MapWpfControlType(el.Name.LocalName);

            return ResolveClrTypeName(el.Name.LocalName, el.Name.NamespaceName);
        }

        private string ResolveClrTypeName(string raw, string? xmlNs = null)
        {
            var colon = raw.IndexOf(':');
            if (colon > 0)
            {
                var prefix = raw.Substring(0, colon);
                var typeName = raw.Substring(colon + 1);
                if (_clrNamespaces.TryGetValue(prefix, out var clrNs)) return $"global::{clrNs}.{typeName}";
            }

            if (!string.IsNullOrEmpty(xmlNs) && xmlNs!.StartsWith("clr-namespace:", StringComparison.Ordinal))
            {
                var rest = xmlNs.Substring("clr-namespace:".Length);
                var semi = rest.IndexOf(';');
                var clrNs = semi >= 0 ? rest.Substring(0, semi) : rest;
                return $"global::{clrNs}.{raw}";
            }

            return MapWpfControlType(raw);
        }

        private static string MapWpfControlType(string name)
        {
            return name switch
            {
                "Window" => "global::System.Windows.Window",
                "UserControl" => "global::System.Windows.Controls.UserControl",
                "Border" => "global::System.Windows.Controls.Border",
                "Grid" => "global::System.Windows.Controls.Grid",
                "StackPanel" => "global::System.Windows.Controls.StackPanel",
                "DockPanel" => "global::System.Windows.Controls.DockPanel",
                "Canvas" => "global::System.Windows.Controls.Canvas",
                "TextBlock" => "global::System.Windows.Controls.TextBlock",
                "TextBox" => "global::System.Windows.Controls.TextBox",
                "Button" => "global::System.Windows.Controls.Button",
                "CheckBox" => "global::System.Windows.Controls.CheckBox",
                "RadioButton" => "global::System.Windows.Controls.RadioButton",
                "ListBox" => "global::System.Windows.Controls.ListBox",
                "ComboBox" => "global::System.Windows.Controls.ComboBox",
                "Slider" => "global::System.Windows.Controls.Slider",
                "ProgressBar" => "global::System.Windows.Controls.ProgressBar",
                "ScrollViewer" => "global::System.Windows.Controls.ScrollViewer",
                "Rectangle" => "global::System.Windows.Shapes.Rectangle",
                "Ellipse" => "global::System.Windows.Shapes.Ellipse",
                _ => $"global::System.Windows.Controls.{name}"
            };
        }

        private static string ResolveDependencyPropertyExpr(string clrType, string propName)
        {
            if (propName is "Background" or "Foreground" or "BorderBrush" or "BorderThickness" or "Padding"
                or "FontSize" or "FontWeight")
            {
                if (clrType.EndsWith(".TextBlock", StringComparison.Ordinal) &&
                    propName is "Background" or "Foreground" or "Padding" or "FontSize" or "FontWeight")
                    return $"{clrType}.{propName}Property";
                if (clrType.EndsWith(".Border", StringComparison.Ordinal) &&
                    propName is "Background" or "BorderBrush" or "BorderThickness" or "Padding")
                    return $"{clrType}.{propName}Property";
            }

            return $"{clrType}.{propName}Property";
        }

        private static bool IsEventName(string propName)
        {
            return propName is "Click" or "Checked" or "Unchecked" or "TextChanged" or "SelectionChanged" or "Loaded"
                or "Closed";
        }

        private static bool IsContentControl(string localName)
        {
            return localName is "Window" or "UserControl" or "Button" or "CheckBox" or "RadioButton" or "ScrollViewer";
        }

        private static string FormatPropertyValue(string propName, string value)
        {
            return propName switch
            {
                "Width" or "Height" or "MinWidth" or "MinHeight" or "MaxWidth" or "MaxHeight" or "FontSize" or "Opacity"
                    or "Value" or "Minimum" or "Maximum" or "StrokeThickness" or "RadiusX"
                    or "RadiusY" => FormatDouble(value),
                "IsEnabled" or "IsChecked" or "IsReadOnly" or "AcceptsReturn" or "Focusable" => value.Equals("true",
                    StringComparison.OrdinalIgnoreCase)
                    ? "true"
                    : "false",
                "Margin" or "Padding" or "BorderThickness" => FormatThickness(value),
                "CornerRadius" => FormatCornerRadius(value),
                "Background" or "Foreground" or "BorderBrush" or "Fill" or "Stroke" => FormatBrush(value),
                "Orientation" => $"global::System.Windows.Controls.Orientation.{value}",
                "HorizontalAlignment" or "HorizontalContentAlignment" =>
                    $"global::System.Windows.HorizontalAlignment.{value}",
                "VerticalAlignment" or "VerticalContentAlignment" =>
                    $"global::System.Windows.VerticalAlignment.{value}",
                "TextWrapping" => $"global::System.Windows.TextWrapping.{value}",
                "TextAlignment" => $"global::System.Windows.TextAlignment.{value}",
                "Visibility" => $"global::System.Windows.Visibility.{value}",
                "FontWeight" => $"global::System.Windows.FontWeights.{value}",
                _ => FormatStringLiteral(value)
            };
        }

        private static string FormatDouble(string raw)
        {
            if (raw.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return "double.NaN";
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
                ? d.ToString(CultureInfo.InvariantCulture)
                : "0.0";
        }

        private static string FormatThickness(string raw)
        {
            var parts = ParseDoubles(raw);
            return parts.Length switch
            {
                1 => $"new global::System.Windows.Thickness({parts[0].ToString(CultureInfo.InvariantCulture)})",
                2 =>
                    $"new global::System.Windows.Thickness({parts[0].ToString(CultureInfo.InvariantCulture)}, {parts[1].ToString(CultureInfo.InvariantCulture)}, {parts[0].ToString(CultureInfo.InvariantCulture)}, {parts[1].ToString(CultureInfo.InvariantCulture)})",
                4 =>
                    $"new global::System.Windows.Thickness({parts[0].ToString(CultureInfo.InvariantCulture)}, {parts[1].ToString(CultureInfo.InvariantCulture)}, {parts[2].ToString(CultureInfo.InvariantCulture)}, {parts[3].ToString(CultureInfo.InvariantCulture)})",
                _ => "default(global::System.Windows.Thickness)"
            };
        }

        private static string FormatCornerRadius(string raw)
        {
            var parts = ParseDoubles(raw);
            return parts.Length switch
            {
                1 => $"new global::System.Windows.CornerRadius({parts[0].ToString(CultureInfo.InvariantCulture)})",
                4 =>
                    $"new global::System.Windows.CornerRadius({parts[0].ToString(CultureInfo.InvariantCulture)}, {parts[1].ToString(CultureInfo.InvariantCulture)}, {parts[2].ToString(CultureInfo.InvariantCulture)}, {parts[3].ToString(CultureInfo.InvariantCulture)})",
                _ => "default(global::System.Windows.CornerRadius)"
            };
        }

        private static string FormatGridLength(string raw)
        {
            var t = raw.Trim();
            if (t.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return "global::System.Windows.GridLength.Auto";
            if (t == "*") return "new global::System.Windows.GridLength(1.0, global::System.Windows.GridUnitType.Star)";
            if (t.EndsWith("*", StringComparison.Ordinal))
            {
                var factor = double.Parse(t.Substring(0, t.Length - 1), CultureInfo.InvariantCulture);
                return
                    $"new global::System.Windows.GridLength({factor.ToString(CultureInfo.InvariantCulture)}, global::System.Windows.GridUnitType.Star)";
            }

            return
                $"new global::System.Windows.GridLength({FormatDouble(t)}, global::System.Windows.GridUnitType.Pixel)";
        }

        private static string FormatBrush(string raw)
        {
            var t = raw.Trim();
            if (t.StartsWith("#", StringComparison.Ordinal))
            {
                var hex = t.Substring(1);
                byte a = 255, r = 0, g = 0, b = 0;
                if (hex.Length == 6)
                {
                    r = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    g = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    b = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                }
                else if (hex.Length == 8)
                {
                    a = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    r = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    g = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    b = byte.Parse(hex.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                }

                return
                    $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Color.FromArgb({a}, {r}, {g}, {b}))";
            }

            return $"new global::System.Windows.Media.SolidColorBrush(global::System.Windows.Media.Colors.{t})";
        }

        private static double[] ParseDoubles(string raw)
        {
            var tokens = raw.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);
            var list = new double[tokens.Length];
            for (var i = 0; i < tokens.Length; i++)
                double.TryParse(tokens[i], NumberStyles.Float, CultureInfo.InvariantCulture, out list[i]);
            return list;
        }

        private static string FormatStringLiteral(string value)
        {
            return "\"" + value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n") + "\"";
        }

        private void ReportDiagnostic(DiagnosticDescriptor desc, XObject? node, params object[] args)
        {
            var loc = Location.None;
            if (node is IXmlLineInfo li && li.HasLineInfo())
            {
                var pos = new LinePosition(Math.Max(0, li.LineNumber - 1), Math.Max(0, li.LinePosition - 1));
                loc = Location.Create(_filePath, default, new LinePositionSpan(pos, pos));
            }

            _spc.ReportDiagnostic(Diagnostic.Create(desc, loc, args));
        }

        private string NextVar(string prefix)
        {
            return $"{prefix}_{++_varCounter}";
        }
    }
}
