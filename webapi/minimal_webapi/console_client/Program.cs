using NeoDEEX.Diagnostics;
using NeoDEEX.Security;
using NeoDEEX.ServiceModel.Biz;
using NeoDEEX.ServiceModel.Client;
using NeoDEEX.ServiceModel.Client.Biz;
using NeoDEEX.ServiceModel.Client.Data;
using NeoDEEX.ServiceModel.Data;
using Spectre.Console;
using System.Data;
using System.Net.Http.Json;

namespace console_client;

internal static class Program
{
    private static FoxUserInfoContext? _UserInfo;

    static async Task Main()
    {
        AnsiConsole.MarkupLine("[green]Fox Web API Console Client Sample...[/]");
        AnsiConsole.WriteLine();

        //await LoginUsingHttpClient();
        await LoginUsingServiceClient();
        await InvokeBasicDataService();
        //await ShowTargetUrl();
        //await ExecuteParallelDemo();
    }

    record UserCredential(string UserId, string Password);
    record LoginResponse(string AccessToken);

    static async Task LoginUsingHttpClient()
    {
        AnsiConsole.MarkupLine($"[cyan]> Invoking Login...[/]");
        UserCredential user = new("admin", "pwd0");
        HttpClient client = FoxHttpClientFactory.Instance;
        string url = FoxNamedUrl.GetTargetUrl(null, "api/login");
        var httpResponse = await client.PostAsJsonAsync(url, user);
        var loginResponse = await httpResponse.Content.ReadFromJsonAsync<LoginResponse>();
        AnsiConsole.MarkupLine($"[yellow]Access token:[/] [gray]{loginResponse?.AccessToken}[/]");
        if (loginResponse == null)
        {
            AnsiConsole.MarkupLine("[red]Login failed.[/]");
            Environment.Exit(-1);
        }
        _UserInfo = FoxUserInfoContext.VersionIndependentDeserialize(loginResponse.AccessToken);
        AnsiConsole.WriteLine();
    }

    static async Task LoginUsingServiceClient()
    {
        AnsiConsole.MarkupLine($"[cyan]> Invoking Login...[/]");
        FoxBizServiceClient client = new("api/bizservice");
        FoxBizRequest request = new("BizLogic", "Login");
        request["userId"] = "admin";
        request["password"] = "pwd0";
        FoxBizResponse response = await client.InvokeAsync("login", request);
        string? accessToken = response.Result as string;
        AnsiConsole.MarkupLine($"[yellow]Access token:[/] [gray]{accessToken}[/]");
        if (accessToken == null)
        {
            AnsiConsole.MarkupLine("[red]Login failed.[/]");
            Environment.Exit(-1);
        }
        _UserInfo = FoxUserInfoContext.VersionIndependentDeserialize(accessToken);
        AnsiConsole.WriteLine();
    }

    // DispatchDataService 를 호출하는 엔드포인트 호출
    static async Task InvokeBasicDataService(string queryId = "products.get_all")
    {
        AnsiConsole.MarkupLine($"[cyan]> Invoking Basic Data Service...[/]");
        AnsiConsole.MarkupLine($"[yellow]QueryId:[/] [gray]{queryId}[/]");
        _UserInfo?.SetCallContext();
        FoxDataServiceClient client = new("api/dataservice")
        {
            DebugDump = true,
            WriteIndented = true,
            WriteApiVersion = true,
        };
        FoxDataRequest request = new(queryId);
        FoxDataResponse response = await client.ExecuteDataSetAsync(request);
        response.DataSet.Dump();
        AnsiConsole.WriteLine();
    }

    static async Task ShowTargetUrl()
    {
        AnsiConsole.MarkupLine($"[cyan]> Service URL Test...[/]");

        var client1 = new FoxDataServiceClient("https://localhost:7153/api/dataservice");
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #1:[/] [gray]{client1.ServiceUrl}[/]");
        var client2 = new FoxDataServiceClient("local_dev", "/api/dataservice");
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #2:[/] [gray]{client2.ServiceUrl}[/]");
        var client3 = new FoxDataServiceClient("/api/dataservice");
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #3:[/] [gray]{client3.ServiceUrl}[/]");
        var client4 = new FoxDataServiceClient(String.Empty)
        {
            ServiceUrl = "https://localhost:7153/api/dataservice"
        };
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #4:[/] [gray]{client4.ServiceUrl}[/]");
        var client5 = new FoxDataServiceClient(FoxNamedUrl.GetTargetUrl("local_dev", "/api/dataservice"));
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #5:[/] [gray]{client5.ServiceUrl}[/]");
        var client6 = new FoxDataServiceClient(FoxNamedUrl.GetTargetUrl(null, "/api/dataservice"));
        AnsiConsole.MarkupLine($"[yellow]TargetUrl #6:[/] [gray]{client6.ServiceUrl}[/]");

        AnsiConsole.WriteLine();
    }

    static async Task ExecuteParallelDemo()
    {
        FoxDataRequest[] requests = [
            new("products.get") {
                Operation = FoxDataOperations.ExecuteDataSet,
                Parameters = { ["product_id"] = "PROD001" }
            },
            new("products.get") {
                Operation = FoxDataOperations.ExecuteDataSet,
                Parameters = { ["product_id"] = "PROD002" }
            },
            new("products.get") {
                Operation = FoxDataOperations.ExecuteDataSet,
                Parameters = { ["product_id"] = "PROD003" }
            }
        ];
        await ExecuteSerial();
        // 주) 순차적으로 호출하는 경우 하나의 DB 연결이 사용되고 병렬 호출의 경우 여러 DB 연결이 사용될 수 있으므로
        //     DB 연결에 시간이 소모되어 오히려 병렬 호출이 느려질 수 있다.
        //     따라서 호출을 한번 더 수행하면 병렬 호출이 더 빠른 것을 확인할 수 있다.
        await ExecuteParallel(true);
        await ExecuteParallel();

        // 순차적으로 여러 호출을 수행하는 예제.
        async Task ExecuteSerial()
        {
            AnsiConsole.MarkupLine($"[cyan]> Invoking Serial Demo...[/]");
            _UserInfo?.SetCallContext();
            FoxDataServiceClient client = new("api/dataservice");
            FoxStopwatchEx stopwatch = FoxStopwatchEx.StartNew();
            List<FoxDataResponse> responses = [];
            for (int i = 0; i < requests.Length; i++)
            {
                FoxDataResponse response = await client.ExecuteDataSetAsync(requests[i]);
                responses.Add(response);
            }
            stopwatch.Stop();
            AnsiConsole.MarkupLine($"[yellow]Resutls:[/]");
            foreach (var response in responses)
            {
                AnsiConsole.MarkupLine($"    [gray]{response.DataSet.Tables[0].Rows[0]["product_name"]}[/]");
            }
            AnsiConsole.MarkupLine($"[yellow]Elapsed Time:[/] [gray]{stopwatch.ElapsedMilliseconds,8:N3} ms[/]");
            AnsiConsole.WriteLine();
        }

        // 병렬적으로 여러 호출을 수행하는 예제.
        async Task ExecuteParallel(bool warmup = false)
        {
            if (!warmup)
                AnsiConsole.MarkupLine($"[cyan]> Invoking Parallel Demo...[/]");
            _UserInfo?.SetCallContext();
            FoxDataServiceClient client = new("api/dataservice");
            FoxStopwatchEx stopwatch = FoxStopwatchEx.StartNew();
            FoxDataResponse[] responses = await client.ExecuteParallelAsync(requests);
            stopwatch.Stop();
            if (!warmup)
            {
                AnsiConsole.MarkupLine($"[yellow]Resutls:[/]");
                foreach (var response in responses)
                {
                    AnsiConsole.MarkupLine($"    [gray]{response.DataSet.Tables[0].Rows[0]["product_name"]}[/]");
                }
                AnsiConsole.MarkupLine($"[yellow]Elapsed Time:[/] [gray]{stopwatch.ElapsedMilliseconds,8:N3} ms[/]");
                AnsiConsole.WriteLine();
            }
        }

    }

    static void Dump(this DataSet? ds)
    {
        if (ds == null)
        {
            AnsiConsole.MarkupLine("[red]DataSet is null[/]");
            return;
        }
        DataTable dt = ds.Tables[0];
        Table table = new Table().BorderColor(Color.Gray);
        foreach (DataColumn col in dt.Columns)
        {
            table.AddColumn(col.ColumnName);
        }
        foreach (DataRow row in dt.Rows)
        {
            table.AddRow(row.ItemArray.Select(item => "[gray]" + (item?.ToString() ?? string.Empty) + "[/]").ToArray());
        }
        AnsiConsole.MarkupLine($"[yellow]Records:[/] [gray]{dt.Rows.Count}[/]");
        AnsiConsole.Write(table);
    }
}
