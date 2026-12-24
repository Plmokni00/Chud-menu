namespace PlayFab.CloudScriptModels
{
    public class ExecuteFunctionResult : global::PlayFab.SharedModels.PlayFabResultCommon
    {
        public object FunctionResult;
    }
}

namespace PlayFab.Json
{
    public class JsonObject
    {
        public JsonObject() { }
        public void Add(string key, object value) => throw null;
    }
}

namespace PlayFab.SharedModels
{
    public class PlayFabBaseModel
    {
    }
    public class PlayFabResultCommon : global::PlayFab.SharedModels.PlayFabBaseModel
    {
    }
}
