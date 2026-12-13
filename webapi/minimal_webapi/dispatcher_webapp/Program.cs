using NeoDEEX.Data;
using NeoDEEX.Security;
using NeoDEEX.ServiceModel.Biz;
using NeoDEEX.ServiceModel.Data;
using NeoDEEX.ServiceModel.Services.Biz;
using NeoDEEX.ServiceModel.WebApi;

namespace dispatcher_webapp;

public class Program
{
    public static void Main(string[] args)
    {
        var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        FoxDatabaseConfig.ExternalConfiguration = config;

        var builder = WebApplication.CreateBuilder(args);
        // Add services to the container.
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.ConfigureFoxBizService();
        app.UseFoxAuthentication();
        // Configure the HTTP request pipeline.
        app.UseHttpsRedirection();
        app.UseAuthorization();

        // Data Service Help Page API 엔드포인트
        // Help Page 는 인증을 요구하지 않는다.
        app.MapGet("api/dataservice/{action}", async (string action, HttpRequest request) =>
        {
            return await request.DispatchDataServiceHelpPage(action);
        });
        // 인증된 사용자 만을 허용하는 Data Service API 엔드포인트
        app.MapPost("api/dataservice/{action}", async (string action, HttpRequest request) =>
        {
            return await request.DispatchDataServiceAsync(action);
        });

        // 익명 호출을 허용하는 Biz Service API 엔드포인트
        FoxBizServiceDispatchOptions bizServiceOptions = new()
        { 
            UseAuthorization = false,
            UseTypeInfo = false,
            DetailedErrorInfo = true,
        };
        // Biz Service Help Page API 엔드포인트
        // Help Page 는 인증을 요구하지 않는다.
        app.MapGet("api/bizservice/{action}", async (string action, HttpRequest request) =>
        {
            return await request.DispatchBizServiceHelpPage(action);
        });
        // 인증된 사용자 만을 허용하는 Biz Service API 엔드포인트
        app.MapPost("api/bizservice/{action}", async (string action, HttpRequest request) =>
        {
            return await request.DispatchBizServiceAsync(action, bizServiceOptions);
        });
        // 웹 클라이언트 친화적인 로그인 API 엔드포인트
        app.MapPost("api/login", (HttpRequest request, UserCredential credential) =>
        {
            FoxBizRequest bizRequest = new("BizLogic", "Login");
            bizRequest["userId"] = credential.UserId;
            bizRequest["password"] = credential.Password;
            FoxBizResponse bizResponse = request.DispatchBizRequest((svc) => svc.Execute(bizRequest), bizServiceOptions);
            string? token = bizResponse.Result as string;
            return  new { AccessToken = token };
        });
        // 닷넷 클라이언트 친화적인 로그인 API 엔드 포인트
        app.MapPost("api/bizservice/login", async (HttpRequest httpRequest) =>
        {
            try
            {
                FoxBizRequest? bizRequest = await httpRequest.GetBizRequestAsync(bizServiceOptions);
                if (bizRequest == null || bizRequest.ClassId != "BizLogic" || bizRequest.MethodId != "Login")
                {
                    if (bizServiceOptions.DetailedErrorInfo)
                    {
                        string msg = "Invalid Login Request. ClassId and MethodId must be 'BizLogic' and 'Login'.";
                        throw new FoxWebApiException(msg, 400);
                    }
                    else
                    {
                        return Results.BadRequest();
                    }
                }
                FoxBizResponse bizResponse = httpRequest.DispatchBizRequest((svc) => svc.Execute(bizRequest), bizServiceOptions);
                return httpRequest.GetBizResult(bizResponse, bizServiceOptions);
            }
            catch (Exception ex)
            {
                return ex.CreateErrorResult(bizServiceOptions.DetailedErrorInfo, bizServiceOptions.ReturnServerInfo);
            }
        });

        // 익명 호출을 허용하는 Data Service API 엔드포인트
        FoxDataServiceDispatchOptions dataServiceOptions = new()
        {
            UseTypeInfo = false,
            UseAuthorization = false,
        };
        app.MapGet("api/product/{product_id}", (HttpRequest httpRequest, string product_id) =>
        {
            if (httpRequest.HttpContext.FoxSimpleAuthorize(dataServiceOptions.UseAuthorization) == null)
            {
                return Results.Unauthorized();
            }
            try
            {
                // 주) 이렇게 고정된 QueryId 를 사용하는 엔드포인트라면
                // Fox Data Sevice 를 사용하지 않고 직접 FoxDbAccess 를 사용하여 데이터를 조회하는 것이 더 효율적일 수 있다.
                // 하지만 이 예제에서는 Fox Data Service 를 사용하는 방법을 보여주기 위해서 이렇게 구현하였다.
                FoxDataRequest dataRequest = new("products.get");
                dataRequest["product_id"] = product_id;
                FoxDataResponse dataResponse = httpRequest.DispatchDataRequest((svc) => svc.ExecuteDataSet(dataRequest), dataServiceOptions);
                if (dataResponse.DataSet == null || dataResponse.DataSet.Tables.Count == 0 || dataResponse.DataSet.Tables[0].Rows.Count == 0)
                {
                    return Results.NotFound();
                }
                return httpRequest.GetDataResult(dataResponse, dataServiceOptions);
            }
            catch(Exception ex)
            {
                return ex.CreateErrorResult(dataServiceOptions.DetailedErrorInfo, dataServiceOptions.ReturnServerInfo);
            }
        });
        // DispatchDataMethod 를 사용하는 예제
        app.MapPost("api/dataservice/resultset", async (HttpRequest httpRequest) =>
        {
            return await httpRequest.DispatchDataMethodAsync((svc, req) => svc.ExecuteDataSet(req));
        });
        // DispatchDataRequest 를 사용하는 예제
        // 허용된 QueryId 만을 수행하는 Data Service API 엔드 포인트
        app.MapPost("api/dataservice/restricted", async (HttpRequest httpRequest) =>
        {
            // 주) 이 엔드포인트는 DispatchDataServiceAsync 나 DispatchDataMethodAsync 를 사용하지 않기 때문에
            // 인증 여부를 확인하지 않는다. 필요한 경우에는 FoxSimpleAuthorize 를 사용하여 인증 여부를 확인할 수 있다.
            FoxDataRequest? dataRequest = await httpRequest.GetDataRequestAsync(dataServiceOptions);
            string[] allowedQueryIds = ["products.get", "products.get_by_name"];
            if (dataRequest == null || !allowedQueryIds.Contains(dataRequest.QueryId.ToLower()))
            {
                return Results.Forbid();
            }

            FoxDataResponse dataResponse = httpRequest.DispatchDataRequest((svc) => svc.ExecuteDataSet(dataRequest), dataServiceOptions);
            return httpRequest.GetDataResult(dataResponse, dataServiceOptions);
        });

        // IsAuthenticated 예제 API 엔드포인트
        app.MapGet("api/whoami", (HttpRequest httpRequest) =>
        {
            FoxUserInfoContext? ctx = FoxWebApiAuthentication.IsAuthenticated(httpRequest.HttpContext);
            string userId = ctx?.UserId ?? "Anonymous";
            return userId;
        });

        app.Run();
    }
}

class UserCredential
{
    public string? UserId { get; set; }
    public string? Password { get; set; }
}