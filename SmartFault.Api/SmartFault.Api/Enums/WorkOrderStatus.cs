namespace SmartFault.Api.Enums;

// Web'deki aynı enum ile aynı değerler ve aynı sıra.
// Created..Completed (0..5) ileri merdiven; Cancelled/OnHold/Rejected dışarıda ve sona eklenir.
public enum WorkOrderStatus { Created, Assigned, Accepted, TeamOnTheWay, InProgress, Completed, Cancelled, OnHold, Rejected }
