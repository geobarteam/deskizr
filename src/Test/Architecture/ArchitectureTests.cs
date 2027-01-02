using System.Reflection;
using System.Text.RegularExpressions;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using Deskizr.Application;
using Deskizr.Application.Shared.Domain;
using LanguageExt;
using Shouldly;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;
using Type = System.Type;

namespace Deskizr.Test.Architecture;

public sealed partial class ArchitectureTests
{
    private static readonly Assembly s_application = typeof(ApplicationRegistration).Assembly;
    private static readonly string s_root = Regex.Escape(s_application.GetName().Name!);
    private static readonly ArchUnitNET.Domain.Architecture s_architecture = new ArchLoader().LoadAssemblies(s_application).Build();

    /// <summary>The API assemblies of the solution: every referenced Deskizr.Host.*.Api.</summary>
    private static readonly Assembly[] s_apis = typeof(ArchitectureTests).Assembly.GetReferencedAssemblies()
        .Where(name => name.Name is { } n && n.StartsWith("Deskizr.Host.", StringComparison.Ordinal) && n.EndsWith(".Api", StringComparison.Ordinal))
        .Select(Assembly.Load)
        .ToArray();

    private static IEnumerable<Type> ApplicationTypes => s_application.GetTypes().Where(type => !type.Name.Contains('<', StringComparison.Ordinal) && type.Namespace is not null);

    private static IEnumerable<Type> InLayer(string layer) => ApplicationTypes.Where(type => LayerOf(type) == layer);

    /// <summary>The layer of a type: Domain, Handlers, Queries or Infrastructure (also for Shared), Root for the registration, or null.</summary>
    private static string? LayerOf(Type type) => Regex.Match(type.Namespace ?? string.Empty, $@"^{s_root}\.(?:[A-Z]\w*)\.(Domain|Handlers|Queries|Infrastructure)(?:\..+)?$") is { Success: true } m ? m.Groups[1].Value : null;

    private static string? ModuleOf(Type type) => Regex.Match(type.Namespace ?? string.Empty, $@"^{s_root}\.([A-Z]\w*)\.(?:Domain|Handlers|Queries|Infrastructure)(?:\..+)?$") is { Success: true } m && m.Groups[1].Value != "Shared" ? m.Groups[1].Value : null;

    private static string Layer(string layer) => $@"^{s_root}\.[A-Z]\w*\.{layer}(\..+)?$";

    // ---- BR-4: the onion, inside one project ----

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Domain_depends_on_no_other_layer_of_the_solution_and_not_on_Contracts()
    {
        Types().That().ResideInNamespaceMatching(Layer("Domain"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(Layer("(?:Handlers|Queries|Infrastructure)"))
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching($@"^{Regex.Escape("Deskizr")}\.Contracts(\..+)?$")
            .Because("BR-4: Domain depends on nothing of the solution but Shared/Domain")
            .WithoutRequiringPositiveResults()
            .Check(s_architecture);
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Domain_depends_on_no_framework_but_the_base_library_and_LanguageExt()
    {
        Types().That().ResideInNamespaceMatching(Layer("Domain"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^Microsoft\.")
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^System\.Net\.Http")
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^System\.Data")
            .Because("BR-4: Domain depends on no framework but the base library and LanguageExt")
            .WithoutRequiringPositiveResults()
            .Check(s_architecture);
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Handlers_depend_never_on_Infrastructure_EF_Core_configuration_or_an_HTTP_client()
    {
        Types().That().ResideInNamespaceMatching(Layer("Handlers"))
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(Layer("Infrastructure"))
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^Microsoft\.EntityFrameworkCore")
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^Microsoft\.Extensions\.Configuration")
            .AndShould().NotDependOnAnyTypesThat().HaveFullNameMatching(@"^System\.Net\.Http\.(?:HttpClient|IHttpClientFactory)$")
            .Because("BR-4: Handlers depend on Domain, Contracts and interfaces only")
            .WithoutRequiringPositiveResults()
            .Check(s_architecture);
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Queries_depend_never_on_a_repository_and_never_save()
    {
        Types().That().ResideInNamespaceMatching(Layer("Queries"))
            .Should().NotDependOnAnyTypesThat().HaveNameEndingWith("Repository")
            .AndShould().NotDependOnAnyTypesThat().HaveFullNameMatching($@"^{Regex.Escape(typeof(IUnitOfWork).FullName!)}$")
            .AndShould().NotDependOnAnyTypesThat().ResideInNamespaceMatching(Layer("Infrastructure"))
            .Because("BR-4: Queries read through the read-only view of the data store and never save")
            .WithoutRequiringPositiveResults()
            .Check(s_architecture);
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Infrastructure_implements_every_repository_and_gateway_interface_Domain_declares()
    {
        var contracts = ApplicationTypes
            .Where(type => type.IsInterface && LayerOf(type) == "Domain")
            .Where(type => type.Name.EndsWith("Repository", StringComparison.Ordinal) || type.Name.EndsWith("Gateway", StringComparison.Ordinal));
        var unimplemented = contracts
            .Where(contract => !ApplicationTypes.Any(type => type.IsClass && !type.IsAbstract && LayerOf(type) == "Infrastructure" && contract.IsAssignableFrom(type)))
            .Select(contract => contract.FullName);
        unimplemented.ShouldBeEmpty("BR-4: a repository or gateway interface of Domain has no implementation in Infrastructure");
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_Application_references_no_host_and_no_web_framework()
    {
        s_application.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .Where(name => name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || name.StartsWith("Deskizr.Host.", StringComparison.Ordinal))
            .ShouldBeEmpty("BR-4: Application references a host or a web framework");
    }

    [Fact]
    [Trait("Rule", "BR-4")]
    public void BR4_The_time_comes_from_the_clock_never_from_the_system_clock_directly()
    {
        var sources = Directory.EnumerateFiles(Path.Combine(SolutionRoot(), "src", "Application"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Contains("obj") && !path.EndsWith("SystemClock.cs", StringComparison.Ordinal));
        var offenders = sources
            .Where(path => SystemClockRead().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(SolutionRoot(), path));
        offenders.ShouldBeEmpty("BR-4: a file of Application reads the system clock; take IClock");
    }

    [GeneratedRegex(@"\bDateTime(?:Offset)?\.(?:Now|UtcNow|Today)\b")]
    private static partial Regex SystemClockRead();

    // ---- BR-5: a module is a vertical slice ----

    [Fact]
    [Trait("Rule", "BR-5")]
    public void BR5_Every_type_of_Application_stands_in_a_module_s_Domain_Handlers_Queries_or_Infrastructure_or_in_Shared()
    {
        var allowed = new Regex($@"^{s_root}$|^{s_root}\.Shared\.(?:Domain|Infrastructure)(?:\..+)?$|^{s_root}\.[A-Z]\w*\.(?:Domain|Handlers|Queries|Infrastructure)(?:\..+)?$");
        ApplicationTypes
            .Where(type => !allowed.IsMatch(type.Namespace!))
            .Select(type => type.FullName)
            .ShouldBeEmpty("BR-5: a type stands outside the four folders of a module and outside Shared");
    }

    [Fact]
    [Trait("Rule", "BR-5")]
    public void BR5_A_module_reaches_another_only_through_its_query_interfaces_or_through_Contracts()
    {
        var modules = ApplicationTypes.Select(ModuleOf).OfType<string>().Distinct().ToList();
        foreach (var module in modules)
        {
            foreach (var other in modules.Where(other => other != module))
            {
                Types().That().ResideInNamespaceMatching($@"^{s_root}\.{Regex.Escape(module)}\.")
                    .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching($@"^{s_root}\.{Regex.Escape(other)}\.(?:Domain|Handlers|Infrastructure)(?:\..+)?$")
                    .AndShould().NotDependOnAnyTypesThat().HaveFullNameMatching($@"^{s_root}\.{Regex.Escape(other)}\.Queries\.[^.]+\.[^I]\w*$")
                    .Because($"BR-5: {module} reaches {other} only through its query interfaces or through Contracts")
                    .WithoutRequiringPositiveResults()
                    .Check(s_architecture);
            }
        }
    }

    // ---- BR-6: handlers and queries ----

    [Fact]
    [Trait("Rule", "BR-6")]
    public void BR6_A_handler_is_one_interface_and_one_class_in_its_own_folder_with_one_method_Handle_returning_Either()
    {
        UseCases("Handlers", "Handler", "Handle").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Rule", "BR-6")]
    public void BR6_A_query_is_one_interface_and_one_class_in_its_own_folder_with_one_method_Execute_returning_Either()
    {
        UseCases("Queries", "Query", "Execute").ShouldBeEmpty();
    }

    [Fact]
    [Trait("Rule", "BR-6")]
    public void BR6_A_command_and_every_DTO_is_a_record_in_Contracts_and_nowhere_else()
    {
        ApplicationTypes
            .Where(type => Regex.IsMatch(type.Name, "(?:Command|Dto|Request|Response)$"))
            .Select(type => type.FullName)
            .ShouldBeEmpty("BR-6: a command or a DTO is defined in Application; it belongs in Contracts");
        var contracts = Assembly.Load("Deskizr.Contracts");
        contracts.GetTypes()
            .Where(type => Regex.IsMatch(type.Name, "(?:Command|Dto|Request|Response)$") && !IsRecord(type))
            .Select(type => type.FullName)
            .ShouldBeEmpty("BR-6: a command or a DTO of Contracts is not a record");
    }

    [Fact]
    [Trait("Rule", "BR-6")]
    public void BR6_A_handler_never_calls_another_handler()
    {
        InLayer("Handlers")
            .Where(type => type.IsClass && type.Name.EndsWith("Handler", StringComparison.Ordinal))
            .SelectMany(handler => handler.GetConstructors().SelectMany(ctor => ctor.GetParameters()).Select(p => (handler, p.ParameterType)))
            .Where(pair => pair.ParameterType.Name.EndsWith("Handler", StringComparison.Ordinal))
            .Select(pair => $"{pair.handler.FullName} takes {pair.ParameterType.Name}")
            .ShouldBeEmpty("BR-6: a handler takes another handler; what two handlers share is a domain rule or a service");
    }

    [Fact]
    [Trait("Rule", "BR-6")]
    public void BR6_No_mediator_and_no_dispatcher_between_a_controller_and_a_handler()
    {
        new[] { s_application }.Concat(s_apis)
            .SelectMany(assembly => assembly.GetReferencedAssemblies().Select(name => name.Name ?? string.Empty))
            .Where(name => Regex.IsMatch(name, "^(?:MediatR|Mediator|Wolverine|Brighter)", RegexOptions.IgnoreCase))
            .ShouldBeEmpty("BR-6: a mediator is referenced; the controller takes the handler's interface");
    }

    // ---- BR-8: a service is a helper without a use case of its own ----

    [Fact]
    [Trait("Rule", "BR-8")]
    public void BR8_The_suffixes_in_use_are_Handler_Query_Repository_Gateway_Service_and_no_Dao_Manager_Provider_Helper()
    {
        ApplicationTypes
            .Where(type => Regex.IsMatch(type.Name, "(?:Dao|Manager|Provider|Helper)$"))
            .Select(type => type.FullName)
            .ShouldBeEmpty("BR-8: a type carries a suffix that is not in use");
    }

    [Fact]
    [Trait("Rule", "BR-8")]
    public void BR8_A_controller_depends_only_on_handler_and_query_interfaces_never_on_a_service_a_repository_or_the_data_store()
    {
        var controllers = s_apis.SelectMany(api => api.GetTypes()).Where(type => type.IsClass && !type.IsAbstract && IsController(type));
        controllers
            .SelectMany(controller => controller.GetConstructors().SelectMany(ctor => ctor.GetParameters()).Select(p => (controller, p.ParameterType)))
            .Where(pair => !IsUseCaseInterface(pair.ParameterType) && !IsLogger(pair.ParameterType))
            .Select(pair => $"{pair.controller.FullName} takes {pair.ParameterType.Name}")
            .ShouldBeEmpty("BR-8: a controller takes something other than a handler or query interface");
    }

    [Fact]
    [Trait("Rule", "BR-8")]
    public void BR8_A_domain_service_has_no_outside_dependency_and_no_service_saves_on_its_own()
    {
        var services = ApplicationTypes.Where(type => type.IsClass && type.Name.EndsWith("Service", StringComparison.Ordinal)).ToList();
        services
            .Where(service => LayerOf(service) == "Domain")
            .SelectMany(service => service.GetConstructors().SelectMany(ctor => ctor.GetParameters()).Select(p => (service, p.ParameterType)))
            .Where(pair => pair.ParameterType.Assembly != typeof(object).Assembly && LayerOf(pair.ParameterType) != "Domain")
            .Select(pair => $"{pair.service.FullName} takes {pair.ParameterType.Name}")
            .ShouldBeEmpty("BR-8: a domain service takes an outside dependency");
        services
            .SelectMany(service => service.GetConstructors().SelectMany(ctor => ctor.GetParameters()).Select(p => (service, p.ParameterType)))
            .Where(pair => pair.ParameterType == typeof(IUnitOfWork) || pair.ParameterType.Name == "DataStore")
            .Select(pair => $"{pair.service.FullName} takes {pair.ParameterType.Name}")
            .ShouldBeEmpty("BR-8: a service saves on its own; the handler saves once");
    }

    // ---- helpers ----

    /// <summary>The faults of the use cases of a layer: each class &lt;UseCase&gt;&lt;Suffix&gt; in &lt;Module&gt;.&lt;Layer&gt;.&lt;UseCase&gt; with its one interface and its one method.</summary>
    private static IEnumerable<string> UseCases(string layer, string suffix, string method)
    {
        var classes = InLayer(layer).Where(type => type.IsClass && !type.IsAbstract && type.Name.EndsWith(suffix, StringComparison.Ordinal));
        foreach (var type in classes)
        {
            var useCase = type.Name[..^suffix.Length];
            var ns = type.Namespace!;
            if (!Regex.IsMatch(ns, $@"^{s_root}\.[A-Z]\w*\.{layer}\.{Regex.Escape(useCase)}$"))
            {
                yield return $"{type.FullName} is not in a folder {layer}/{useCase} of its module";
            }

            var contract = type.GetInterfaces().FirstOrDefault(i => i.Name == $"I{useCase}{suffix}" && i.Namespace == ns);
            if (contract is null)
            {
                yield return $"{type.FullName} does not implement I{useCase}{suffix} of its own folder";
                continue;
            }

            var methods = contract.GetMethods();
            if (methods.Length != 1 || methods[0].Name != method)
            {
                yield return $"{contract.FullName} has not exactly one method {method}";
                continue;
            }

            var parameters = methods[0].GetParameters();
            if (parameters.Length == 0 || parameters[^1].ParameterType != typeof(CancellationToken))
            {
                yield return $"{contract.FullName}.{method} does not take a cancellation token last";
            }

            if (!ReturnsEither(methods[0].ReturnType))
            {
                yield return $"{contract.FullName}.{method} does not return Task<Either<Error, T>>";
            }
        }
    }

    private static bool ReturnsEither(Type returnType) =>
        returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>)
        && returnType.GetGenericArguments()[0] is { IsGenericType: true } inner
        && inner.GetGenericTypeDefinition() == typeof(Either<,>)
        && inner.GetGenericArguments()[0] == typeof(Error);

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$", BindingFlags.Public | BindingFlags.Instance) is not null;

    private static bool IsController(Type type) => type.BaseType is { } baseType && (baseType.FullName == "Microsoft.AspNetCore.Mvc.ControllerBase" || IsController(baseType));

    private static bool IsUseCaseInterface(Type type) => type.IsInterface && type.Assembly == s_application
        && (type.Name.EndsWith("Handler", StringComparison.Ordinal) || type.Name.EndsWith("Query", StringComparison.Ordinal));

    private static bool IsLogger(Type type) => type.FullName is { } name && name.StartsWith("Microsoft.Extensions.Logging.ILogger", StringComparison.Ordinal);

    // ---- BR-13: a test waits for the condition it needs, never for a fixed time ----

    [Fact]
    [Trait("Rule", "BR-13")]
    public void BR13_A_test_waits_for_a_condition_with_a_time_limit_never_for_a_fixed_time()
    {
        var offenders = Directory.EnumerateFiles(Path.Combine(SolutionRoot(), "src", "Test"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"))
            .SelectMany(path => File.ReadLines(path).Select((text, index) => (Source: path, Text: text, Number: index + 1)))
            .Where(found => !found.Text.TrimStart().StartsWith("//", StringComparison.Ordinal) && FixedWait().IsMatch(found.Text))
            .Select(found => $"BR-13: `{Path.GetRelativePath(SolutionRoot(), found.Source).Replace('\\', '/')}:{found.Number}` waits a fixed time: wait for the condition");
        offenders.ShouldBeEmpty("BR-13: a test waits a fixed time; wait for the condition it needs, with a time limit");
    }

    [Fact]
    [Trait("Rule", "BR-13")]
    public void BR13_A_browser_test_class_closes_its_pages_when_its_test_ends()
    {
        var offenders = Directory.EnumerateFiles(Path.Combine(SolutionRoot(), "src", "Test", "Integration"), "*Tests.cs", SearchOption.AllDirectories)
            .Select(path => (Source: path, Text: File.ReadAllText(path)))
            .Where(found => BrowserTestClass().IsMatch(found.Text) && !PagesClosedAtTheEnd().IsMatch(found.Text))
            .Select(found => Path.GetRelativePath(SolutionRoot(), found.Source).Replace('\\', '/'));
        offenders.ShouldBeEmpty("BR-13: a browser test class leaves its pages open; its DisposeAsync calls fixture.ClosePagesAsync() first");
    }

    /// <summary>A test class that takes the parity harness, or one of its variants.</summary>
    [GeneratedRegex(@"\bclass \w+Tests\(\w*ParityFixture fixture\)")]
    private static partial Regex BrowserTestClass();

    /// <summary>The end of a test that closes its pages before anything else.</summary>
    [GeneratedRegex(@"Task DisposeAsync\(\)\s*(?:=>|\{\s*await)\s*fixture\.ClosePagesAsync\(\);")]
    private static partial Regex PagesClosedAtTheEnd();

    /// <summary>A fixed wait: a thread sleep, a task delay with a constant, or a browser's wait for a timeout.</summary>
    [GeneratedRegex(@"\b(?:Thread\.Sleep\s*\(|Task\.Delay\s*\(\s*(?:[\d_]+|TimeSpan\.From(?:Milliseconds|Seconds|Minutes)\s*\(\s*[\d_.]+\s*\))\s*[,)]|WaitForTimeoutAsync\s*\()")]
    private static partial Regex FixedWait();

    /// <summary>The folder that holds the solution file, found upwards from the test's output folder.</summary>
    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.EnumerateFiles("*.sln*").Any())
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("No solution file above the test's output folder.");
    }
}
