using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GsHoangAnh.Api.Models;

public class IncidentRpCheckBody
{
    public string Code { get; set; }
    public string Subject { get; set; }
    public string Handler { get; set; }

    [MaxLength(20)]
    public string HandlerName { get; set; }
    public DateTime DateOfForm { get; set; }
    public string TimeOfForm { get; set; }
    public DateTime DateOfOccurrence { get; set; }
    public string TimeOfOccurrence { get; set; }
    [MaxLength(10)]
    public string Creator { get; set; }

    [MaxLength(20)]
    public string CreatorName { get; set; }
    [MaxLength(10)]
    public string ContactPerson { get; set; }

    [MaxLength(20)]
    public string ContactPersonName { get; set; }
    [MaxLength(10)]
    public string Checker { get; set; }

    [MaxLength(20)]
    public string CheckerName { get; set; }
    [MaxLength(500)]
    public string IssueDes { get; set; }
    [MaxLength(500)]
    public string ResolutionDes { get; set; }
    [MaxLength(10)]
    public string Processor { get; set; }

    [MaxLength(20)]
    public string ProcessorName { get; set; }
    [MaxLength(20)]
    public string FormSerial { get; set; }
    [MaxLength(10)]
    public string IssueCate { get; set; }
    [MaxLength(10)]
    public string ImpactScope { get; set; }
    [MaxLength(10)]
    public string Extension { get; set; }
    public string UrgencyLevel { get; set; }
    [MaxLength(10)]
    public string HandlingStatus { get; set; }
    [MaxLength(15)]
    public string SourceOfIssue { get; set; }
    public DateTime? DateComplete { get; set; }
    [MaxLength(4)]
    public string DepartCode { get; set; }

    [MaxLength(100)]
    public string DepartName { get; set; }

    public DateTime CreateDate { get; set; }

    public IncidentStatus Status { get; set; }

    [MaxLength(300)]
    public string Images { get; set; }
    //
    //link image
    public string LinkImage { get; set; }
    public string LinkImageRemove { get; set; }
}