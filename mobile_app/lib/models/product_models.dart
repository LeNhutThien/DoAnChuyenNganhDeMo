import 'analysis_models.dart';

class ProductSummary {
  final int id;
  final String? barcode;
  final String name;
  final int productTypeId;
  final String productTypeCode;
  final int categoryId;
  final String categoryName;
  final String? brand;
  final String? origin;
  final String? imageUrl;
  final String? dataSource;
  final String verificationStatus;

  ProductSummary({
    required this.id,
    this.barcode,
    required this.name,
    required this.productTypeId,
    required this.productTypeCode,
    required this.categoryId,
    required this.categoryName,
    this.brand,
    this.origin,
    this.imageUrl,
    this.dataSource,
    required this.verificationStatus,
  });

  factory ProductSummary.fromJson(Map<String, dynamic> json) {
    return ProductSummary(
      id: (json['id'] is int) ? json['id'] as int : int.tryParse((json['id'] ?? '0').toString()) ?? 0,
      barcode: json['barcode']?.toString(),
      name: (json['name'] ?? '').toString(),
      productTypeId: (json['productTypeId'] is int)
          ? json['productTypeId'] as int
          : int.tryParse((json['productTypeId'] ?? '0').toString()) ?? 0,
      productTypeCode: (json['productTypeCode'] ?? '').toString(),
      categoryId: (json['categoryId'] is int)
          ? json['categoryId'] as int
          : int.tryParse((json['categoryId'] ?? '0').toString()) ?? 0,
      categoryName: (json['categoryName'] ?? '').toString(),
      brand: json['brand']?.toString(),
      origin: json['origin']?.toString(),
      imageUrl: json['imageUrl']?.toString(),
      dataSource: json['dataSource']?.toString(),
      verificationStatus: (json['verificationStatus'] ?? 'CHUA_XAC_MINH').toString(),
    );
  }
}

class ProductIngredientItem {
  final int ingredientId;
  final String name;
  final String? scientificName;
  final int position;
  final String? concentration;
  final String? note;

  ProductIngredientItem({
    required this.ingredientId,
    required this.name,
    this.scientificName,
    required this.position,
    this.concentration,
    this.note,
  });

  factory ProductIngredientItem.fromJson(Map<String, dynamic> json) {
    return ProductIngredientItem(
      ingredientId: (json['ingredientId'] is int)
          ? json['ingredientId'] as int
          : int.tryParse((json['ingredientId'] ?? '0').toString()) ?? 0,
      name: (json['name'] ?? '').toString(),
      scientificName: json['scientificName']?.toString(),
      position: (json['position'] is int) ? json['position'] as int : 0,
      concentration: json['concentration']?.toString(),
      note: json['note']?.toString(),
    );
  }
}

class ProductDetail {
  final int id;
  final String? barcode;
  final String name;
  final int productTypeId;
  final String productTypeCode;
  final int categoryId;
  final String categoryName;
  final String? brand;
  final String? manufacturer;
  final String? origin;
  final String? imageUrl;
  final String? description;
  final String? rawIngredients;
  final String? dataSource;
  final String verificationStatus;
  final List<ProductIngredientItem> ingredients;
  final AnalysisResult? analysis;
  final bool isFavorite;

  ProductDetail({
    required this.id,
    this.barcode,
    required this.name,
    required this.productTypeId,
    required this.productTypeCode,
    required this.categoryId,
    required this.categoryName,
    this.brand,
    this.manufacturer,
    this.origin,
    this.imageUrl,
    this.description,
    this.rawIngredients,
    this.dataSource,
    required this.verificationStatus,
    this.ingredients = const [],
    this.analysis,
    this.isFavorite = false,
  });

  factory ProductDetail.fromJson(Map<String, dynamic> json) {
    final rawIngredients = (json['ingredients'] as List<dynamic>? ?? []);
    return ProductDetail(
      id: (json['id'] is int) ? json['id'] as int : int.tryParse((json['id'] ?? '0').toString()) ?? 0,
      barcode: json['barcode']?.toString(),
      name: (json['name'] ?? '').toString(),
      productTypeId: (json['productTypeId'] is int)
          ? json['productTypeId'] as int
          : int.tryParse((json['productTypeId'] ?? '0').toString()) ?? 0,
      productTypeCode: (json['productTypeCode'] ?? '').toString(),
      categoryId: (json['categoryId'] is int)
          ? json['categoryId'] as int
          : int.tryParse((json['categoryId'] ?? '0').toString()) ?? 0,
      categoryName: (json['categoryName'] ?? '').toString(),
      brand: json['brand']?.toString(),
      manufacturer: json['manufacturer']?.toString(),
      origin: json['origin']?.toString(),
      imageUrl: json['imageUrl']?.toString(),
      description: json['description']?.toString(),
      rawIngredients: json['rawIngredients']?.toString(),
      dataSource: json['dataSource']?.toString(),
      verificationStatus: (json['verificationStatus'] ?? 'CHUA_XAC_MINH').toString(),
      ingredients: rawIngredients
          .map((e) => ProductIngredientItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      analysis: json['analysis'] is Map<String, dynamic>
          ? AnalysisResult.fromJson(json['analysis'] as Map<String, dynamic>)
          : null,
      isFavorite: json['isFavorite'] == true,
    );
  }
}

class CategoryItem {
  final int id;
  final int productTypeId;
  final String productTypeCode;
  final String name;
  final String? description;

  CategoryItem({
    required this.id,
    required this.productTypeId,
    required this.productTypeCode,
    required this.name,
    this.description,
  });

  factory CategoryItem.fromJson(Map<String, dynamic> json) {
    return CategoryItem(
      id: (json['id'] is int) ? json['id'] as int : int.tryParse((json['id'] ?? '0').toString()) ?? 0,
      productTypeId: (json['productTypeId'] is int)
          ? json['productTypeId'] as int
          : int.tryParse((json['productTypeId'] ?? '0').toString()) ?? 0,
      productTypeCode: (json['productTypeCode'] ?? '').toString(),
      name: (json['name'] ?? '').toString(),
      description: json['description']?.toString(),
    );
  }
}

class PagedResult<T> {
  final List<T> items;
  final int page;
  final int pageSize;
  final int totalCount;
  final int totalPages;

  PagedResult({
    required this.items,
    required this.page,
    required this.pageSize,
    required this.totalCount,
    required this.totalPages,
  });

  bool get hasMore => page < totalPages;
}
