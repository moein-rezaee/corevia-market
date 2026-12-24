using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DidarSyncService.Infrastructure.Data.Migrations;

public partial class InitialDidarPersistence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "didar");

        migrationBuilder.CreateTable(
            name: "ProductSnapshot",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Version = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Building"),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                TotalProducts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                FailedProducts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_ProductSnapshot", x => x.Id));

        migrationBuilder.CreateTable(
            name: "OrderSyncHistory",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DidarOrderId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                OrderNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                DidarStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                SepidarOrderId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SepidarInvoiceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                SepidarCustomerId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                CustomerCreated = table.Column<bool>(type: "bit", nullable: false),
                ItemCount = table.Column<int>(type: "int", nullable: false),
                TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "IRR"),
                Attempt = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                MaxAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ErrorStackTrace = table.Column<string>(type: "nvarchar(max)", nullable: true),
                RequestPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ResponsePayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ProcessingDurationMs = table.Column<long>(type: "bigint", nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "BackgroundJob")
            },
            constraints: table => table.PrimaryKey("PK_OrderSyncHistory", x => x.Id));

        migrationBuilder.CreateTable(
            name: "SyncCursor",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                StringValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                DateTimeValue = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LongValue = table.Column<long>(type: "bigint", nullable: true),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()")
            },
            constraints: table => table.PrimaryKey("PK_SyncCursor", x => x.Id));

        migrationBuilder.CreateTable(
            name: "SyncOutbox",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                Attempt = table.Column<int>(type: "int", nullable: false),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                LastAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, defaultValue: "Unknown"),
                LastErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                LastErrorStackTrace = table.Column<string>(type: "nvarchar(max)", nullable: true),
                LockedUntil = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LockOwner = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_SyncOutbox", x => x.Id));

        migrationBuilder.CreateTable(
            name: "WebhookHistory",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Topic = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, defaultValue: "Didar"),
                HttpMethod = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "POST"),
                Endpoint = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                RequestHeaders = table.Column<string>(type: "nvarchar(max)", nullable: true),
                RequestBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Received"),
                ResponseBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ResponseStatusCode = table.Column<int>(type: "int", nullable: true),
                ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ErrorStackTrace = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ProviderAction = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                ProviderEntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                ProcessingDurationMs = table.Column<long>(type: "bigint", nullable: true),
                ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CallerIpAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                CallerUserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                WebhookSignature = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                SignatureValid = table.Column<bool>(type: "bit", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_WebhookHistory", x => x.Id));

        migrationBuilder.CreateTable(
            name: "ProductProjection",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ProviderProductId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ProviderProductCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ProductTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                StockQuantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                RegularPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                UnitTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                CategoryTitle = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                ImageUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Weight = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                RawVersionHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                RawPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductProjection", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductProjection_ProductSnapshot_SnapshotId",
                    column: x => x.SnapshotId,
                    principalSchema: "didar",
                    principalTable: "ProductSnapshot",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProductSyncHistory",
            schema: "didar",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ProviderProductId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ProviderProductCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                DidarProductId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                ProductTitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                StockQuantity = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                RegularPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                Attempt = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                MaxAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ErrorStackTrace = table.Column<string>(type: "nvarchar(max)", nullable: true),
                RequestPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ResponsePayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ProcessingDurationMs = table.Column<long>(type: "bigint", nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "SYSDATETIMEOFFSET()"),
                CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsInitialSync = table.Column<bool>(type: "bit", nullable: false),
                Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "BackgroundJob")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductSyncHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProductSyncHistory_ProductSnapshot_SnapshotId",
                    column: x => x.SnapshotId,
                    principalSchema: "didar",
                    principalTable: "ProductSnapshot",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex("IX_OrderSyncHistory_BatchId", "OrderSyncHistory", "BatchId", "didar");
        migrationBuilder.CreateIndex("IX_OrderSyncHistory_DidarOrderId", "OrderSyncHistory", "DidarOrderId", "didar");
        migrationBuilder.CreateIndex("IX_OrderSyncHistory_DidarOrderId_Status", "OrderSyncHistory", new[] { "DidarOrderId", "Status" }, "didar");
        migrationBuilder.CreateIndex("IX_OrderSyncHistory_StartedAt", "OrderSyncHistory", "StartedAt", "didar");
        migrationBuilder.CreateIndex("IX_OrderSyncHistory_Status", "OrderSyncHistory", "Status", "didar");
        migrationBuilder.CreateIndex("UX_OrderSyncHistory_DidarOrderId_Success", "OrderSyncHistory", "DidarOrderId", "didar", unique: true, filter: "[Status] = 'Success'");
        migrationBuilder.CreateIndex("IX_ProductProjection_Provider_Code_IsDeleted", "ProductProjection", new[] { "Provider", "ProviderProductCode", "IsDeleted" }, "didar");
        migrationBuilder.CreateIndex("IX_ProductProjection_SnapshotId_IsDeleted", "ProductProjection", new[] { "SnapshotId", "IsDeleted" }, "didar");
        migrationBuilder.CreateIndex("UX_ProductProjection_Snapshot_Code_Active", "ProductProjection", new[] { "SnapshotId", "ProviderProductCode" }, "didar", unique: true, filter: "[IsDeleted] = 0");
        migrationBuilder.CreateIndex("IX_ProductSnapshot_Provider_IsActive", "ProductSnapshot", new[] { "Provider", "IsActive" }, "didar");
        migrationBuilder.CreateIndex("UX_ProductSnapshot_Provider_Active", "ProductSnapshot", new[] { "Provider", "IsActive" }, "didar", unique: true, filter: "[IsActive] = 1");
        migrationBuilder.CreateIndex("UX_ProductSnapshot_Provider_Version", "ProductSnapshot", new[] { "Provider", "Version" }, "didar", unique: true);
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_BatchId", "ProductSyncHistory", "BatchId", "didar");
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_ProviderProductCode", "ProductSyncHistory", "ProviderProductCode", "didar");
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_ProviderProductId", "ProductSyncHistory", "ProviderProductId", "didar");
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_SnapshotId", "ProductSyncHistory", "SnapshotId", "didar");
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_StartedAt", "ProductSyncHistory", "StartedAt", "didar");
        migrationBuilder.CreateIndex("IX_ProductSyncHistory_Status", "ProductSyncHistory", "Status", "didar");
        migrationBuilder.CreateIndex("UX_SyncCursor_Name", "SyncCursor", "Name", "didar", unique: true);
        migrationBuilder.CreateIndex("IX_SyncOutbox_LockedUntil", "SyncOutbox", "LockedUntil", "didar");
        migrationBuilder.CreateIndex("IX_SyncOutbox_Status_NextAttemptAt", "SyncOutbox", new[] { "Status", "NextAttemptAt" }, "didar");
        migrationBuilder.CreateIndex("UX_SyncOutbox_Type_Key", "SyncOutbox", new[] { "Type", "Key" }, "didar", unique: true);
        migrationBuilder.CreateIndex("IX_WebhookHistory_EntityType", "WebhookHistory", "EntityType", "didar");
        migrationBuilder.CreateIndex("IX_WebhookHistory_EntityType_EntityId", "WebhookHistory", new[] { "EntityType", "EntityId" }, "didar");
        migrationBuilder.CreateIndex("IX_WebhookHistory_ReceivedAt", "WebhookHistory", "ReceivedAt", "didar");
        migrationBuilder.CreateIndex("IX_WebhookHistory_Status", "WebhookHistory", "Status", "didar");
        migrationBuilder.CreateIndex("IX_WebhookHistory_Topic", "WebhookHistory", "Topic", "didar");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ProductProjection", schema: "didar");
        migrationBuilder.DropTable(name: "ProductSyncHistory", schema: "didar");
        migrationBuilder.DropTable(name: "OrderSyncHistory", schema: "didar");
        migrationBuilder.DropTable(name: "SyncCursor", schema: "didar");
        migrationBuilder.DropTable(name: "SyncOutbox", schema: "didar");
        migrationBuilder.DropTable(name: "WebhookHistory", schema: "didar");
        migrationBuilder.DropTable(name: "ProductSnapshot", schema: "didar");
    }
}
