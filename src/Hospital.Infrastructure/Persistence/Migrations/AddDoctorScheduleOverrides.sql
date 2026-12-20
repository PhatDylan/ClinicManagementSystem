IF OBJECT_ID(N'dbo.DoctorScheduleOverrides', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[DoctorScheduleOverrides]
    (
        [Id] int IDENTITY(1,1) NOT NULL,
        [DoctorScheduleId] int NOT NULL,
        [Date] date NOT NULL,
        [DoctorId] int NOT NULL,
        [ConsultationRoomId] int NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        [CreatedByUserId] int NOT NULL,
        [CreatedAtUtc] datetime2(0) NOT NULL,
        CONSTRAINT [PK_DoctorScheduleOverrides]
            PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DoctorScheduleOverrides_Time]
            CHECK ([StartTime] < [EndTime]),
        CONSTRAINT [FK_DoctorScheduleOverrides_DoctorSchedules_DoctorScheduleId]
            FOREIGN KEY ([DoctorScheduleId])
            REFERENCES [dbo].[DoctorSchedules] ([DoctorScheduleID]),
        CONSTRAINT [FK_DoctorScheduleOverrides_Doctors_DoctorId]
            FOREIGN KEY ([DoctorId])
            REFERENCES [dbo].[Doctors] ([DoctorID]),
        CONSTRAINT [FK_DoctorScheduleOverrides_ConsultationRooms_ConsultationRoomId]
            FOREIGN KEY ([ConsultationRoomId])
            REFERENCES [dbo].[ConsultationRooms] ([Id])
    );

    CREATE UNIQUE INDEX [UX_DoctorScheduleOverrides_Schedule_Date]
        ON [dbo].[DoctorScheduleOverrides] ([DoctorScheduleId], [Date]);

    CREATE INDEX [IX_DoctorScheduleOverrides_Doctor_Date]
        ON [dbo].[DoctorScheduleOverrides] ([DoctorId], [Date]);
END;
