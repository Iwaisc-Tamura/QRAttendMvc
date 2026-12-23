namespace QRAttendMvc.Models
{
    public class AttendeeSearchRow
    {
        public string KaisaiCd { get; set; } = "";
        public string CooperateCd { get; set; } = "";
        public string CompanyName { get; set; } = "";
        public string CompanyNameKana { get; set; } = "";
        public string WorkerId { get; set; } = "";
        public string WorkerName { get; set; } = "";
        public string WorkerNameKana { get; set; } = "";

        public string? BirthDate { get; set; }
        public string? LastInTime { get; set; }
        public string? LastOutTime { get; set; }
        public string? ExcludeDate { get; set; }

        public string PrimeOffice { get; set; } = "";

        public string? ParticipantType { get; set; }
        public string? AttendanceDate1 { get; set; }
        public string? AttendanceDate2 { get; set; }
        public string? EntryTime2 { get; set; }
        public string? ExitTime2 { get; set; }

        public static IReadOnlyList<(string Key, string Header, Func<AttendeeSearchRow, string?> Value)> TrainingColumns { get; } =
        [
            ("type", "区分", r => r.ParticipantType),
            ("company", "所属名／会社名", r => r.CompanyName),
            ("workerid", "ID", r => r.WorkerId),
            ("workername", "氏名", r => r.WorkerName),
            ("workernamekana", "氏名（カナ）", r => r.WorkerNameKana),
            ("birth", "生年月日", r => r.BirthDate),
            ("exclude", "名簿対象除外日", r => r.ExcludeDate),
            ("date1", "受講日（1）", r => r.AttendanceDate1),
            ("lastin", "入場記録（1）", r => r.LastInTime),
            ("lastout", "退場記録（1）", r => r.LastOutTime),
            ("date2", "受講日（2）", r => r.AttendanceDate2),
            ("entry2", "入場記録（2）", r => r.EntryTime2),
            ("exit2", "退場記録（2）", r => r.ExitTime2)
        ];
    }
}