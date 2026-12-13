# Fox Web API Dispatcher Example

Fox Web API Dispatcher 는 ASP.NET Minimal Web API 환경에서 Fox Biz/Data Service 에 대한 Web API 를 구현할 수 있도록 제공되는 일련의 확장 메서드들을 지칭합니다. Dispatcher 라는 이름은 HTTP 요청으로 들어온 액션(action)을 적절한 Biz/Data Service 로 전달(dispatch)한다는 의미에서 유래되었습니다.

Fox Web API Dispatcher 가 제공하는 확장 메서드를 통해 간편하고 빠르게 Fox Web API 를 구현할 수 있습니다. 다음 코드는 Fox Biz Service 에 대한 Web API 를 구현하는 예제 입니다. `DisaptchDataService` 확장 메서드는 HTTP 요청의 본문으로부터 JSON 역직렬화를 수행하여 `FoxDataRequest` 객체를 생성하고, `action` 에 해당하는 `FoxDataService` 의 메서드를 호출하며 호출 결과를 나타내는 `FoxDataResponse` 객체를 다시 JSON 으로 직렬화하여 HTTP 응답으로 반환합니다.

```cs
app.MapPost("api/dataservice/{action}", (string action, HttpRequest httpRequest) =>
{
	return httpRequest.DispatchDataService(action);
});
```

Fox Web API Dispatcher 에 대한 상세한 내용은 [Fox Web API Dispatcher 문서](https://doc.neodeex.net/webapi/api/dispatcher/) 를 참고하십시요.

---
