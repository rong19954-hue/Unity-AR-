using System;

namespace Inspection.AR
{
    [Serializable]
    public sealed class IssuePosition
    {
        public float x;
        public float y;
        public float z;

        public IssuePosition(UnityEngine.Vector3 value)
        {
            x = value.x;
            y = value.y;
            z = value.z;
        }
    }

    [Serializable]
    public sealed class CreateIssueRequest
    {
        public string title;
        public string description;
        public string priority;
        public IssuePosition position;
    }

    [Serializable]
    public sealed class IssueResponse
    {
        public string id;
        public string title;
        public string description;
        public string priority;
        public string status;
        public IssuePosition position;
        public string createdAt;
        public string updatedAt;
    }

    [Serializable]
    public sealed class ApiErrorResponse
    {
        public string error;
    }
}
