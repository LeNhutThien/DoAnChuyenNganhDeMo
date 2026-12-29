class ContributionItem {
  final int id;
  final String? barcode;
  final String productName;
  final int productTypeId;
  final String productTypeCode;
  final int categoryId;
  final String categoryName;
  final String? brand;
  final String? manufacturer;
  final String? origin;
  final String? rawIngredients;
  final String status; // CHO_DUYET | DA_DUYET | TU_CHOI
  final DateTime submittedAt;
  final int imageCount;
  final String? rejectionReason;
  final int? approvedProductId;
  final DateTime? reviewedAt;

  ContributionItem({
    required this.id,
    this.barcode,
    required this.productName,
    required this.productTypeId,
    required this.productTypeCode,
    required this.categoryId,
    required this.categoryName,
    this.brand,
    this.manufacturer,
    this.origin,
    this.rawIngredients,
    required this.status,
    required this.submittedAt,
    required this.imageCount,
    this.rejectionReason,
    this.approvedProductId,
    this.reviewedAt,
  });

  factory ContributionItem.fromJson(Map<String, dynamic> json) {
    return ContributionItem(
      id: _asInt(json['id']) ?? 0,
      barcode: json['barcode']?.toString(),
      productName: (json['productName'] ?? '').toString(),
      productTypeId: _asInt(json['productTypeId']) ?? 0,
      productTypeCode: (json['productTypeCode'] ?? '').toString(),
      categoryId: _asInt(json['categoryId']) ?? 0,
      categoryName: (json['categoryName'] ?? '').toString(),
      brand: json['brand']?.toString(),
      manufacturer: json['manufacturer']?.toString(),
      origin: json['origin']?.toString(),
      rawIngredients: json['rawIngredients']?.toString(),
      status: (json['status'] ?? 'CHO_DUYET').toString(),
      submittedAt: DateTime.tryParse((json['submittedAt'] ?? '').toString()) ?? DateTime.now(),
      imageCount: _asInt(json['imageCount']) ?? 0,
      rejectionReason: json['rejectionReason']?.toString(),
      approvedProductId: _asInt(json['approvedProductId']),
      reviewedAt: json['reviewedAt'] != null
          ? DateTime.tryParse(json['reviewedAt'].toString())
          : null,
    );
  }
}

class CreateContributionResponse {
  final int contributionId;
  final String status;
  final int uploadedImageCount;
  final DateTime submittedAt;

  CreateContributionResponse({
    required this.contributionId,
    required this.status,
    required this.uploadedImageCount,
    required this.submittedAt,
  });

  factory CreateContributionResponse.fromJson(Map<String, dynamic> json) {
    return CreateContributionResponse(
      contributionId: _asInt(json['contributionId']) ?? 0,
      status: (json['status'] ?? 'CHO_DUYET').toString(),
      uploadedImageCount: _asInt(json['uploadedImageCount']) ?? 0,
      submittedAt: DateTime.tryParse((json['submittedAt'] ?? '').toString()) ?? DateTime.now(),
    );
  }
}

int? _asInt(dynamic value) {
  if (value == null) return null;
  if (value is int) return value;
  return int.tryParse(value.toString());
}
