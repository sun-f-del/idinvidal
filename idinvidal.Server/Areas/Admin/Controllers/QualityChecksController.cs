using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class QualityChecksController(QualityCheckService service) : ContentControllerBase<QualityCheck, QualityCheckForm>(service)
{
    protected override string ItemName => "品質檢查紀錄";

    // 每筆都併入技術頁的「品質與安全把關」區塊，沒有各自的頁面
    protected override string PublicPath => "/tech-stack";
}
