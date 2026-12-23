using Microsoft.EntityFrameworkCore;

namespace QRAttendMvc.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // =========================
        // 通常テーブル
        // =========================

        public DbSet<Gt01KaisaiEvent> KaisaiEvents => Set<Gt01KaisaiEvent>();
        public DbSet<Gt02EventParticipant> EventParticipants => Set<Gt02EventParticipant>();
        public DbSet<Gm01Employee> Employees => Set<Gm01Employee>();
        public DbSet<Gm02Cooperate> Cooperates => Set<Gm02Cooperate>();
        public DbSet<Gm06JsEmployee> JsEmployees => Set<Gm06JsEmployee>();
        public DbSet<Tt02EntryExit> EntryExitLogs => Set<Tt02EntryExit>();
        public DbSet<TargetEvent> TargetEvents => Set<TargetEvent>();
        public DbSet<Tx01Log> OperationLogs => Set<Tx01Log>();

        // =========================
        // ストアドプロシージャ結果用（キーなし）
        // =========================
        public DbSet<AttendeeSearchSpRow> AttendeeSearchSpRows => Set<AttendeeSearchSpRow>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Gt02EventParticipant>(e =>
            {
                e.ToTable("GT02_EVENT_PARTICIPANT", "dbo");
                e.HasKey(x => new { x.KaisaiCd, x.TrainingKbn, x.TrainingId });
                e.Property(x => x.KaisaiCd).HasColumnName("KAISAI_CD").HasColumnType("char(10)");
                e.Property(x => x.TrainingKbn).HasColumnName("TRAINING_KBN").HasColumnType("char(2)");
                e.Property(x => x.TrainingId).HasColumnName("TRAINING_ID").HasColumnType("varchar(10)");
                e.Property(x => x.CooperateCd).HasColumnName("COOPERATE_CD").HasColumnType("char(10)");
                e.Property(x => x.CompanyName).HasColumnName("COMPANY_NAME");
                e.Property(x => x.FamilyName).HasColumnName("FAMILY_NAME");
                e.Property(x => x.FirstName).HasColumnName("FIRST_NAME");
            });

            // =========================
            // GT01_KAISAI_EVENT
            // =========================
            modelBuilder.Entity<Gt01KaisaiEvent>(e =>
            {
                e.ToTable("GT01_KAISAI_EVENT");
                e.HasKey(x => x.KaisaiCd);

                e.Property(x => x.KaisaiCd).HasColumnName("KAISAI_CD");
                e.Property(x => x.EventKbn).HasColumnName("EVENT_KBN");
                e.Property(x => x.PartnerCd).HasColumnName("PARTNER_CD");
                e.Property(x => x.EventCd).HasColumnName("EVENT_CD");
                e.Property(x => x.EventName).HasColumnName("EVENT_NAME");
                e.Property(x => x.Nendo).HasColumnName("NENDO");
                e.Property(x => x.KaisaiYmd).HasColumnName("KAISAI_YMD");
                e.Property(x => x.BranchCd).HasColumnName("BRANCH_CD");
                e.Property(x => x.BranchName).HasColumnName("BRANCH_NAME");
                e.Property(x => x.Location).HasColumnName("LOCATION");
                e.Property(x => x.ReceptTime).HasColumnName("RECEPT_TIME");
                e.Property(x => x.StartTime).HasColumnName("START_TIME");
                e.Property(x => x.EndTime).HasColumnName("END_TIME");
                e.Property(x => x.TrKbn).HasColumnName("TR_KBN");
                e.Property(x => x.QrKbn).HasColumnName("QR_KBN");
                e.Property(x => x.GroupCd).HasColumnName("GROUP_CD");
            });

            // =========================
            // GM01_EMPLOYEE
            // =========================
            modelBuilder.Entity<Gm01Employee>(e =>
            {
                e.ToTable("GM01_EMPLOYEE");
                e.HasKey(x => new { x.CooperateCd, x.EmployeeCd });

                e.Property(x => x.CooperateCd).HasColumnName("COOPERATE_CD");
                e.Property(x => x.EmployeeCd).HasColumnName("EMPLOYEE_CD");
                e.Property(x => x.FamilyName).HasColumnName("FAMILY_NAME");
                e.Property(x => x.FirstName).HasColumnName("FIRST_NAME");
                e.Property(x => x.FamilyNameKana).HasColumnName("FAMILY_NAME_KANA");
                e.Property(x => x.FirstNameKana).HasColumnName("FIRST_NAME_KANA");
                e.Property(x => x.BirthYmd).HasColumnName("BIRTH_YMD");
                e.Property(x => x.RetireYmd).HasColumnName("RETIRE_YMD");
            });

            // =========================
            // GM02_COOPERATE
            // =========================
            modelBuilder.Entity<Gm02Cooperate>(e =>
            {
                e.ToTable("GM02_COOPERATE");
                e.HasKey(x => x.CooperateCd);

                e.Property(x => x.CooperateCd).HasColumnName("COOPERATE_CD");
                e.Property(x => x.CompanyName).HasColumnName("COMPANY_NAME");
                e.Property(x => x.CompanyNameKana).HasColumnName("COMPANY_NAME_KANA");
                e.Property(x => x.ApplySYmd).HasColumnName("APPLY_S_YMD");
                e.Property(x => x.ApplyEYmd).HasColumnName("APPLY_E_YMD");
            });

            // =========================
            // GM06_JS_EMPLOYEE
            // =========================
            modelBuilder.Entity<Gm06JsEmployee>(e =>
            {
                e.ToTable("GM06_JS_EMPLOYEE");
                e.HasKey(x => x.SyainNo);

                e.Property(x => x.SyainNo).HasColumnName("SYAIN_NO").HasMaxLength(5).IsUnicode(false);
                e.Property(x => x.FamilyName).HasColumnName("FAMILY_NAME").HasMaxLength(20);
                e.Property(x => x.FirstName).HasColumnName("FIRST_NAME").HasMaxLength(18);
                e.Property(x => x.FamilyNameKana).HasColumnName("FAMILY_NAME_KANA").HasMaxLength(60);
                e.Property(x => x.FirstNameKana).HasColumnName("FIRST_NAME_KANA").HasMaxLength(60);
                e.Property(x => x.BusyoCd).HasColumnName("BUSYO_CD").HasColumnType("char(5)");
                e.Property(x => x.BusyoName).HasColumnName("BUSYO_NAME").HasMaxLength(60);
            });

            // =========================
            // TT02_ENTRY_EXIT
            // =========================
            modelBuilder.Entity<Tt02EntryExit>(e =>
            {
                e.ToTable("TT02_ENTRY_EXIT");
                e.HasKey(x => new { x.KaisaiCd, x.EmployeeCd });

                e.Property(x => x.KaisaiCd).HasColumnName("KAISAI_CD");
                e.Property(x => x.EmployeeCd).HasColumnName("EMPLOYEE_CD");
                e.Property(x => x.CooperateCd).HasColumnName("COOPERATE_CD");
                e.Property(x => x.CompanyName).HasColumnName("COMPANY_NAME");
                e.Property(x => x.FamilyName).HasColumnName("FAMILY_NAME");
                e.Property(x => x.FirstName).HasColumnName("FIRST_NAME");
                e.Property(x => x.FamilyNameKana).HasColumnName("FAMILY_NAME_KANA");
                e.Property(x => x.FirstNameKana).HasColumnName("FIRST_NAME_KANA");
                e.Property(x => x.BirthYmd).HasColumnName("BIRTH_YMD");
                e.Property(x => x.Type).HasColumnName("TYPE");
                e.Property(x => x.EntryTime).HasColumnName("ENTRY_TIME");
                e.Property(x => x.ExitTime).HasColumnName("EXIT_TIME");
                e.Property(x => x.ActionCd).HasColumnName("ACTION_CD");
                e.Property(x => x.TensoFlg).HasColumnName("TENSO_FLG");
                e.Property(x => x.TensoYmdTime).HasColumnName("TENSO_YMD_TIME");
                e.Property(x => x.UTantoCd).HasColumnName("U_TANTO_CD");
                e.Property(x => x.UTimeStamp).HasColumnName("U_TIME_STAMP");
                e.Property(x => x.TempEmployeeCd).HasColumnName("TEMP_EMPLOYEE_CD");
            });

            // =========================
            // TT01_TARGET_EVENT
            // =========================
            modelBuilder.Entity<TargetEvent>(e =>
            {
                e.ToTable("TT01_TARGET_EVENT");
                e.HasKey(x => new { x.BranchCd, x.KaisaiCd });

                e.Property(x => x.BranchCd).HasColumnName("BRANCH_CD");
                e.Property(x => x.KaisaiCd).HasColumnName("KAISAI_CD");
                e.Property(x => x.SelectYmdTime).HasColumnName("SELECT_YMD_TIME");
            });

            // =========================
            // TX01_LOG
            // =========================
            modelBuilder.Entity<Tx01Log>(e =>
            {
                e.ToTable("TX01_LOG");
                e.HasKey(x => x.InsNo);

                e.Property(x => x.InsNo).HasColumnName("INS_NO");
                e.Property(x => x.ScreenId).HasColumnName("SCREEN_ID");
                e.Property(x => x.ActionCd).HasColumnName("ACTION_CD");
                e.Property(x => x.EventCd).HasColumnName("EVENT_CD");
                e.Property(x => x.EmployeeCd).HasColumnName("EMPLOYEE_CD");
                e.Property(x => x.CooperateCd).HasColumnName("COOPERATE_CD");
                e.Property(x => x.FamilyName).HasColumnName("FAMILY_NAME");
                e.Property(x => x.FirstName).HasColumnName("FIRST_NAME");
                e.Property(x => x.BirthYmd).HasColumnName("BIRTH_YMD");
                e.Property(x => x.EntryTime).HasColumnName("ENTRY_TIME");
                e.Property(x => x.ExitTime).HasColumnName("EXIT_TIME");
                e.Property(x => x.ReasonCd).HasColumnName("REASON_CD");

                // ★追加列（検索ワード系）
                e.Property(x => x.SCooperateKana).HasColumnName("S_COOPERATE_KANA");
                e.Property(x => x.SCooperateName).HasColumnName("S_COOPERATE_NAME");
                e.Property(x => x.SBirthYmd).HasColumnName("S_BIRTH_YMD");
                e.Property(x => x.SEmployeeCd).HasColumnName("S_EMPLOYEE_CD");
                e.Property(x => x.SSelect).HasColumnName("S_SELECT");

                e.Property(x => x.UTantoCd).HasColumnName("U_TANTO_CD");
                e.Property(x => x.UTimeStamp).HasColumnName("U_TIME_STAMP");
            });

            // =========================
            // ストアドプロシージャ結果（キーなし）
            // =========================
            modelBuilder.Entity<AttendeeSearchSpRow>().HasNoKey();
        }
    }
}
