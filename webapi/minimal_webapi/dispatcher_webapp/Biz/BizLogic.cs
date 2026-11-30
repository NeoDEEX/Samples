using NeoDEEX.Security;
using NeoDEEX.ServiceModel.Services.Biz;

namespace dispatcher_webapp.Biz;

[FoxBizClass("BizLogic")]
public class BizLogic
{
    [FoxBizMethod]
    public string Login(string userId, string password)
    {
        if ((userId == "admin" && password == "pwd0")
            || (userId == "user1" && password == "pwd1")
            || (userId == "user2" && password == "pwd2"))
        {
            FoxUserInfoContext ctx = new(userId);
            return FoxUserInfoContext.VersionIndependentSerialize(ctx);
        }
        throw new InvalidOperationException("Invalid userId or password.");
    }

    [FoxBizMethod]
    public string Echo(string message)
    {
        return "ECHO: " + message;
    }
}
