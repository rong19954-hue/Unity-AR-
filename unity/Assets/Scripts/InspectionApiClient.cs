using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Inspection.AR
{
    public static class InspectionApiClient
    {
        public static IEnumerator CreateIssue(
            CreateIssueRequest request,
            Action<IssueResponse> onSuccess,
            Action<string> onFailure)
        {
            string json = JsonUtility.ToJson(request);
            using UnityWebRequest webRequest = new UnityWebRequest(ApiConfig.BaseUrl + "/api/issues", "POST");
            webRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.timeout = 15;

            yield return webRequest.SendWebRequest();

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                IssueResponse response = JsonUtility.FromJson<IssueResponse>(webRequest.downloadHandler.text);
                onSuccess?.Invoke(response);
                yield break;
            }

            string message = "上报失败，请检查网络和后端地址。";
            if (!string.IsNullOrWhiteSpace(webRequest.downloadHandler?.text))
            {
                try
                {
                    ApiErrorResponse error = JsonUtility.FromJson<ApiErrorResponse>(webRequest.downloadHandler.text);
                    if (!string.IsNullOrWhiteSpace(error?.error))
                    {
                        message = error.error;
                    }
                }
                catch (Exception)
                {
                    // Keep the user-friendly network fallback.
                }
            }
            onFailure?.Invoke(message + $"（HTTP {webRequest.responseCode}）");
        }
    }
}
