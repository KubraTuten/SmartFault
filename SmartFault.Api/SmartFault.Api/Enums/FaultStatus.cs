namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; Web'deki aynı enum ile birebir aynı olmalı.
public enum FaultStatus { Reported, Reviewed, Assigned, OnTheWay, InProgress, Resolved }
