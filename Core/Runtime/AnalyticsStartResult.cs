namespace RiseOn.Analytics {
    /// <summary>A service's intentional startup outcome; technical failures fault its startup task.</summary>
    public enum AnalyticsStartResult {
        Started,
        ChildDirected,
        EditorPreview,
        Disabled,
        Unsupported
    }
}