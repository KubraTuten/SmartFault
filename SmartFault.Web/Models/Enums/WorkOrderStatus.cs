namespace SmartFault.Web.Models.Enums;

// Created..Completed (0..5) ileri merdiven; Cancelled/OnHold/Rejected dışarıda, sona eklenir.
// OnHold Resume ile PreHoldStatus'a döner; Rejected'da arıza yeniden görevlendirmeye açılır.
public enum WorkOrderStatus { Created, Assigned, Accepted, TeamOnTheWay, InProgress, Completed, Cancelled, OnHold, Rejected }
