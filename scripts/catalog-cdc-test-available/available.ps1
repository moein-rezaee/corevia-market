[CmdletBinding()]
param(
    [string]$Server='localhost', [int]$Port=50186, [string]$User='sync', [string]$Password=$env:SQLSERVER_PASSWORD,
    [string]$Database='Sepidar01', [int]$Creator=12, [int]$UnitRef=1,
    [string]$TitlePrefix='CDC Available Test Product', [string]$CodePrefix='CDC-AVAILABLE', [string]$Image='test.jpeg',
    [string]$MinioEndpoint=$(if($env:MINIO_ENDPOINT){$env:MINIO_ENDPOINT}else{'http://localhost:9001'}),
    [string]$Bucket=$(if($env:MINIO_BUCKET){$env:MINIO_BUCKET}else{'nik-plus'}),
    [string]$AccessKey=$(if($env:MINIO_ACCESS_KEY){$env:MINIO_ACCESS_KEY}else{$env:MINIO_ROOT_USER}),
    [string]$SecretKey=$(if($env:MINIO_SECRET_KEY){$env:MINIO_SECRET_KEY}else{$env:MINIO_ROOT_PASSWORD}),
    [string]$ProductRoot='product', [int]$Quantity=3, [int]$StockRef=2, [int]$FiscalYear=5, [switch]$DryRun
)
$ErrorActionPreference='Stop'; $scriptDir=Split-Path -Parent $MyInvocation.MyCommand.Path; $imagePath=Join-Path $scriptDir $Image
function Invoke-Sql([string]$Query,[switch]$Scalar){Add-Type -AssemblyName System.Data;$c=New-Object System.Data.SqlClient.SqlConnection("Server=$Server,$Port;Database=$Database;User ID=$User;Password=$Password;Encrypt=False;TrustServerCertificate=True;");try{$c.Open();$cmd=$c.CreateCommand();$cmd.CommandText=$Query;$cmd.CommandTimeout=120;if($Scalar){return $cmd.ExecuteScalar()};$r=$cmd.ExecuteReader();while($r.Read()){$row=[ordered]@{};for($i=0;$i-lt$r.FieldCount;$i++){$row[$r.GetName($i)]=$r.GetValue($i)};[pscustomobject]$row};$r.Dispose()}finally{$c.Dispose()}}
function Upload([string]$File,[string]$Key,[string]$Type){$b="$($MinioEndpoint.TrimEnd('/'))/$Bucket";$u="$b/$Key";$a=@('--aws-sigv4','aws:amz:us-east-1:s3','--user',"$AccessKey`:$SecretKey");$c=& curl.exe -sS -o "$env:TEMP\cdc-minio-bucket.out" -w '%{http_code}' @a -X PUT $b;if($LASTEXITCODE-ne 0-or$c-notin @('200','409')){throw "MinIO bucket failed: HTTP $c"};$c=& curl.exe -sS -o "$env:TEMP\cdc-minio-upload.out" -w '%{http_code}' @a -X PUT $u -H "Content-Type: $Type" --data-binary "@$File";if($LASTEXITCODE-ne 0-or$c-ne '200'){throw "MinIO upload failed: HTTP $c"}}
if(-not$DryRun-and[string]::IsNullOrWhiteSpace($Password)){ }elseif(-not$DryRun){throw 'SQL password is required.'};$hasMinioCredentials=-not([string]::IsNullOrWhiteSpace($AccessKey)-or[string]::IsNullOrWhiteSpace($SecretKey));if($hasMinioCredentials-and-not(Test-Path $imagePath)){throw "Image file not found: $imagePath"}
$id=if($DryRun){'<NEXT_ITEM_ID_FROM_FMK_SPGETNEXTID>'}else{[int](Invoke-Sql "SET NOCOUNT ON; DECLARE @id INT; EXEC FMK.spGetNextId @TableName=N'INV.Item', @Id=@id OUTPUT; SELECT @id;" -Scalar)};$sid=if($DryRun){'<NEXT_SUMMARY_ID_FROM_FMK_SPGETNEXTID>'}else{[int](Invoke-Sql "SET NOCOUNT ON; DECLARE @id INT; EXEC FMK.spGetNextId @TableName=N'INV.ItemStockSummary', @Id=@id OUTPUT; SELECT @id;" -Scalar)};$code="$CodePrefix-$(Get-Date -Format yyyyMMddHHmmss)-$id";$title="$TitlePrefix $code";$ext=[IO.Path]::GetExtension($Image).TrimStart('.').ToLowerInvariant();$key="$($ProductRoot.TrimEnd('/'))/$code/image_1.$ext";$sc=$code.Replace("'","''");$st=$title.Replace("'","''")
$q=@"
SET NOCOUNT ON; DECLARE @newId INT=$id,@newSummaryId INT=$sid,@code NVARCHAR(64)=N'$sc',@title NVARCHAR(200)=N'$st';
IF EXISTS(SELECT 1 FROM INV.Item WHERE ItemID=@newId OR Code=@code) THROW 50000,'Generated item already exists.',1;
INSERT INTO INV.Item(ItemID,Type,Code,Title,Title_En,BarCode,UnitRef,SecondaryUnitRef,IsUnitRatioConstant,UnitsRatio,MinimumAmount,MaximumAmount,CanHaveTracing,TracingCategoryRef,IsPricingBasedOnTracing,TaxExempt,TaxExemptPurchase,Sellable,DefaultStockRef,PurchaseGroupRef,SaleGroupRef,CompoundBarcodeRef,ItemCategoryRef,Creator,CreationDate,LastModifier,LastModificationDate,Version,IsActive,AccountSLRef,TaxRate,DutyRate,CodingGroupRef,SerialTracking,Weight,Volume,IranCode) VALUES(@newId,1,@code,@title,@title,NULL,$UnitRef,NULL,1,NULL,NULL,NULL,0,NULL,0,0,0,1,NULL,NULL,NULL,NULL,NULL,$Creator,GETDATE(),$Creator,GETDATE(),0,1,NULL,0,0,NULL,0,NULL,NULL,NULL);
IF EXISTS(SELECT 1 FROM INV.ItemStockSummary WHERE ItemStockSummaryID=@newSummaryId) THROW 50000,'Generated stock summary already exists.',1;
INSERT INTO INV.ItemStockSummary(ItemStockSummaryID,StockRef,ItemRef,TracingRef,[Order],UnitRef,InputQuantity,OutputQuantity,SaleQuantity,SaleWithReserveQuantity,FiscalYearRef,FeedFromClosingOperation) VALUES(@newSummaryId,$StockRef,@newId,NULL,1,$UnitRef,0,0,0,0,$FiscalYear,0);
UPDATE INV.ItemStockSummary SET InputQuantity=InputQuantity+$Quantity WHERE ItemStockSummaryID=@newSummaryId;
SELECT @newId AS InsertedItemId,@code AS InsertedCode,@newSummaryId AS ItemStockSummaryId;
"@
if($DryRun){'Dry-run mode enabled.';if($hasMinioCredentials){"Image: $imagePath";"Object: $key"}else{'Image upload: skipped (MinIO credentials were not provided).'};$q;exit 0};if($hasMinioCredentials){Write-Output "Uploading image: $key";Upload $imagePath $key "image/$ext"}else{Write-Output 'Image upload skipped (MinIO credentials were not provided).'};Write-Output "Inserting product and stock transition 0 -> +$Quantity";Invoke-Sql $q|Write-Output;Write-Output "Done. ProductCode: $code; StockRef: $StockRef"
