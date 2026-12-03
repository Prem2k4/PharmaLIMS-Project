namespace PharmaLIMS.Models;

/// <summary>Categories of material/product master records.</summary>
public enum ProductType
{
    RawMaterial,
    FinishedProduct,
    PackagingMaterial,
    Intermediate,
    Water
}

/// <summary>Data entry type expected for a test result.</summary>
public enum TestDataType
{
    Numeric,
    Text,
    PassFail
}

/// <summary>Lifecycle state of a specification version.</summary>
public enum SpecificationStatus
{
    Draft,
    Active,
    Approved,
    Superseded
}

/// <summary>End-to-end lifecycle of a sample in the LIMS workflow.</summary>
public enum SampleStatus
{
    Registered,
    Accepted,
    Allotted,
    InTesting,
    UnderReview,
    Approved,
    Rejected,
    OnHold,
    OosInvestigation,
    Reported
}

/// <summary>Testing priority of a sample.</summary>
public enum SamplePriority
{
    Routine,
    Urgent,
    Critical
}

/// <summary>Origin/purpose of the sample submitted for testing.</summary>
public enum SampleType
{
    Incoming,
    InProcess,
    Retain,
    Stability,
    Complaint,
    Reference
}

/// <summary>Execution state of an individual sample test.</summary>
public enum SampleTestStatus
{
    Pending,
    Assigned,
    InProgress,
    Completed,
    Cancelled
}

/// <summary>Outcome of a single test result against its specification limit.</summary>
public enum ResultOutcome
{
    Pending,
    Pass,
    Fail,
    Oos
}

/// <summary>Actions a reviewer may take on a completed result.</summary>
public enum ReviewAction
{
    Approve,
    Reject,
    RequestRetest
}

/// <summary>Final batch/sample quality decision recorded at approval.</summary>
public enum ApprovalDecision
{
    Approved,
    Rejected
}

/// <summary>Stages of an OOS investigation.</summary>
public enum OosStatus
{
    Registered,
    PhaseIInvestigation,
    SupervisorReview,
    Conclusion,
    QaApproval,
    Closed
}

/// <summary>Quality decision recorded when an OOS investigation closes.</summary>
public enum OosQualityDecision
{
    Pending,
    BatchAccepted,
    BatchRejected
}
