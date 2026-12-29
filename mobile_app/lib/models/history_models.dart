import 'product_models.dart';

class ScanHistorySummary {
  final int historyId;
  final int? productId;
  final String? productName;
  final String scanType;
  final String? scanValue;
  final DateTime scannedAt;
  final String warningLevel;
  final String dataCompleteness;
  final int totalIngredients;
  final int unknownIngredients;

  ScanHistorySummary({
    required this.historyId,
    this.productId,
    this.productName,
    required this.scanType,
    this.scanValue,
    required this.scannedAt,
    required this.warningLevel,
    required this.dataCompleteness,
    required this.totalIngredients,
    required this.unknownIngredients,
  });

  factory ScanHistorySummary.fromJson(Map<String, dynamic> json) {
    return ScanHistorySummary(
      historyId: (json['historyId'] is int)
          ? json['historyId'] as int
          : int.tryParse((json['historyId'] ?? '0').toString()) ?? 0,
      productId: json['productId'] is int ? json['productId'] as int : null,
      productName: json['productName']?.toString(),
      scanType: (json['scanType'] ?? '').toString(),
      scanValue: json['scanValue']?.toString(),
      scannedAt: DateTime.tryParse((json['scannedAt'] ?? '').toString()) ?? DateTime.now(),
      warningLevel: (json['warningLevel'] ?? 'UNKNOWN').toString(),
      dataCompleteness: (json['dataCompleteness'] ?? 'PARTIAL').toString(),
      totalIngredients: (json['totalIngredients'] is int) ? json['totalIngredients'] as int : 0,
      unknownIngredients: (json['unknownIngredients'] is int) ? json['unknownIngredients'] as int : 0,
    );
  }
}

class WarningDetailItem {
  final int id;
  final int? ingredientId;
  final String detectedName;
  final String warningLevel;
  final String? reason;
  final String? source;
  final String warningGroup; // CA_NHAN | CHUNG | CHEO

  WarningDetailItem({
    required this.id,
    this.ingredientId,
    required this.detectedName,
    required this.warningLevel,
    this.reason,
    this.source,
    required this.warningGroup,
  });

  factory WarningDetailItem.fromJson(Map<String, dynamic> json) {
    return WarningDetailItem(
      id: (json['id'] is int) ? json['id'] as int : 0,
      ingredientId: json['ingredientId'] is int ? json['ingredientId'] as int : null,
      detectedName: (json['detectedName'] ?? '').toString(),
      warningLevel: (json['warningLevel'] ?? 'UNKNOWN').toString(),
      reason: json['reason']?.toString(),
      source: json['source']?.toString(),
      warningGroup: (json['warningGroup'] ?? 'CHUNG').toString(),
    );
  }
}

class ScanHistoryDetail {
  final int historyId;
  final int? productId;
  final ProductSummary? product;
  final String scanType;
  final String? scanValue;
  final DateTime scannedAt;
  final String warningLevel;
  final String dataCompleteness;
  final int totalIngredients;
  final int unknownIngredients;
  final String? conclusion;
  final List<WarningDetailItem> warnings;

  ScanHistoryDetail({
    required this.historyId,
    this.productId,
    this.product,
    required this.scanType,
    this.scanValue,
    required this.scannedAt,
    required this.warningLevel,
    required this.dataCompleteness,
    required this.totalIngredients,
    required this.unknownIngredients,
    this.conclusion,
    this.warnings = const [],
  });

  factory ScanHistoryDetail.fromJson(Map<String, dynamic> json) {
    final rawWarnings = (json['warnings'] as List<dynamic>? ?? []);
    return ScanHistoryDetail(
      historyId: (json['historyId'] is int)
          ? json['historyId'] as int
          : int.tryParse((json['historyId'] ?? '0').toString()) ?? 0,
      productId: json['productId'] is int ? json['productId'] as int : null,
      product: json['product'] is Map<String, dynamic>
          ? ProductSummary.fromJson(json['product'] as Map<String, dynamic>)
          : null,
      scanType: (json['scanType'] ?? '').toString(),
      scanValue: json['scanValue']?.toString(),
      scannedAt: DateTime.tryParse((json['scannedAt'] ?? '').toString()) ?? DateTime.now(),
      warningLevel: (json['warningLevel'] ?? 'UNKNOWN').toString(),
      dataCompleteness: (json['dataCompleteness'] ?? 'PARTIAL').toString(),
      totalIngredients: (json['totalIngredients'] is int) ? json['totalIngredients'] as int : 0,
      unknownIngredients: (json['unknownIngredients'] is int) ? json['unknownIngredients'] as int : 0,
      conclusion: json['conclusion']?.toString(),
      warnings: rawWarnings
          .map((e) => WarningDetailItem.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class FavoriteItem {
  final int favoriteId;
  final DateTime addedAt;
  final ProductSummary product;

  FavoriteItem({
    required this.favoriteId,
    required this.addedAt,
    required this.product,
  });

  factory FavoriteItem.fromJson(Map<String, dynamic> json) {
    return FavoriteItem(
      favoriteId: (json['favoriteId'] is int)
          ? json['favoriteId'] as int
          : int.tryParse((json['favoriteId'] ?? '0').toString()) ?? 0,
      addedAt: DateTime.tryParse((json['addedAt'] ?? '').toString()) ?? DateTime.now(),
      product: ProductSummary.fromJson(json['product'] as Map<String, dynamic>),
    );
  }
}
