class IngredientWarning {
  final String input;
  final int? ingredientId;
  final String name;
  final String matchType; // EXACT | FUZZY | UNKNOWN
  final String warningLevel; // GREEN | YELLOW | RED | UNKNOWN
  final List<String> generalReasons;
  final List<String> personalReasons;
  final List<String> sources;

  IngredientWarning({
    this.input = '',
    this.ingredientId,
    required this.name,
    this.matchType = 'UNKNOWN',
    required this.warningLevel,
    required this.generalReasons,
    required this.personalReasons,
    this.sources = const [],
  });

  factory IngredientWarning.fromJson(Map<String, dynamic> json) {
    return IngredientWarning(
      input: (json['input'] ?? '').toString(),
      ingredientId: _asInt(json['ingredientId']),
      name: (json['canonicalName'] ?? json['input'] ?? json['name'] ?? '').toString(),
      matchType: (json['matchType'] ?? 'UNKNOWN').toString(),
      warningLevel: (json['warningLevel'] ?? 'UNKNOWN').toString(),
      generalReasons: List<String>.from(json['generalReasons'] ?? const []),
      personalReasons: List<String>.from(json['personalReasons'] ?? const []),
      sources: List<String>.from(json['sources'] ?? const []),
    );
  }
}

class AlternativeProduct {
  final int id;
  final String name;
  final String? brand;
  final String warningLevel;
  final String dataCompleteness;
  final bool sameCategory;
  final String summary;

  AlternativeProduct({
    required this.id,
    required this.name,
    this.brand,
    required this.warningLevel,
    this.dataCompleteness = 'PARTIAL',
    this.sameCategory = false,
    required this.summary,
  });

  factory AlternativeProduct.fromJson(Map<String, dynamic> json) {
    final productMap = json['product'] is Map<String, dynamic>
        ? json['product'] as Map<String, dynamic>
        : json;

    return AlternativeProduct(
      id: _asInt(productMap['id'] ?? productMap['productId']) ?? 0,
      name: (productMap['name'] ?? productMap['productName'] ?? '').toString(),
      brand: productMap['brand']?.toString(),
      warningLevel: (json['warningLevel'] ?? 'GREEN').toString(),
      dataCompleteness: (json['dataCompleteness'] ?? 'PARTIAL').toString(),
      sameCategory: json['sameCategory'] == true,
      summary: (json['summary'] ?? '').toString(),
    );
  }
}

class WarningGroups {
  final List<String> chung;
  final List<String> caNhan;
  final List<String> cheo;

  WarningGroups({
    this.chung = const [],
    this.caNhan = const [],
    this.cheo = const [],
  });

  factory WarningGroups.fromJson(Map<String, dynamic>? json) {
    if (json == null) return WarningGroups();
    return WarningGroups(
      chung: List<String>.from(json['chung'] ?? const []),
      caNhan: List<String>.from(json['caNhan'] ?? const []),
      cheo: List<String>.from(json['cheo'] ?? const []),
    );
  }
}

class DataSourceInfo {
  final String sourceCode;
  final String sourceName;
  final String? sourceUrl;
  final String verificationStatus;
  final bool isExternal;
  final bool identityOnly;

  DataSourceInfo({
    this.sourceCode = '',
    this.sourceName = '',
    this.sourceUrl,
    this.verificationStatus = 'CHUA_XAC_MINH',
    this.isExternal = false,
    this.identityOnly = false,
  });

  factory DataSourceInfo.fromJson(Map<String, dynamic>? json) {
    if (json == null) return DataSourceInfo();
    return DataSourceInfo(
      sourceCode: (json['sourceCode'] ?? '').toString(),
      sourceName: (json['sourceName'] ?? '').toString(),
      sourceUrl: json['sourceUrl']?.toString(),
      verificationStatus: (json['verificationStatus'] ?? 'CHUA_XAC_MINH').toString(),
      isExternal: json['isExternal'] == true,
      identityOnly: json['identityOnly'] == true,
    );
  }
}

class InteractionWarningItem {
  final String groupA;
  final String matchedA;
  final String groupB;
  final String matchedB;
  final String severity;
  final String reason;
  final String advice;

  InteractionWarningItem({
    required this.groupA,
    required this.matchedA,
    required this.groupB,
    required this.matchedB,
    required this.severity,
    required this.reason,
    required this.advice,
  });

  factory InteractionWarningItem.fromJson(Map<String, dynamic> json) {
    return InteractionWarningItem(
      groupA: (json['groupA'] ?? '').toString(),
      matchedA: (json['matchedA'] ?? '').toString(),
      groupB: (json['groupB'] ?? '').toString(),
      matchedB: (json['matchedB'] ?? '').toString(),
      severity: (json['severity'] ?? 'YELLOW').toString(),
      reason: (json['reason'] ?? '').toString(),
      advice: (json['advice'] ?? '').toString(),
    );
  }
}

class AnalysisResult {
  final int? productId;
  final String? productName;
  final String? productBrand;
  final String productTypeCode;
  final String warningLevel; // GREEN | YELLOW | RED | UNKNOWN
  final String dataCompleteness; // FULL | PARTIAL
  final String recommendation;
  final bool isPersonalized;
  final int? savedHistoryId;
  final DataSourceInfo dataSource;
  final WarningGroups warningGroups;
  final List<IngredientWarning> ingredients;
  final List<InteractionWarningItem> interactions;
  final List<AlternativeProduct> alternatives;

  AnalysisResult({
    this.productId,
    this.productName,
    this.productBrand,
    this.productTypeCode = '',
    required this.warningLevel,
    this.dataCompleteness = 'PARTIAL',
    required this.recommendation,
    this.isPersonalized = false,
    this.savedHistoryId,
    DataSourceInfo? dataSource,
    WarningGroups? warningGroups,
    required this.ingredients,
    this.interactions = const [],
    this.alternatives = const [],
  })  : dataSource = dataSource ?? DataSourceInfo(),
        warningGroups = warningGroups ?? WarningGroups();

  factory AnalysisResult.fromJson(Map<String, dynamic> json) {
    final productMap = json['product'] as Map<String, dynamic>?;
    final extMap = json['externalProduct'] as Map<String, dynamic>?;
    final rawIngredients = (json['ingredients'] as List<dynamic>? ?? []);
    final rawAlts = (json['saferAlternatives'] as List<dynamic>? ??
        json['alternatives'] as List<dynamic>? ??
        []);
    final rawInteractions = (json['interactions'] as List<dynamic>? ?? []);

    return AnalysisResult(
      productId: _asInt(json['productId'] ?? productMap?['id']),
      productName: (productMap?['name'] ??
              extMap?['productName'] ??
              json['productName'])
          ?.toString(),
      productBrand: (productMap?['brand'] ?? extMap?['brand'])?.toString(),
      productTypeCode: (json['productTypeCode'] ?? '').toString(),
      warningLevel: (json['warningLevel'] ?? 'UNKNOWN').toString(),
      dataCompleteness: (json['dataCompleteness'] ?? 'PARTIAL').toString(),
      recommendation: (json['recommendation'] ?? '').toString(),
      isPersonalized: json['isPersonalized'] == true,
      savedHistoryId: _asInt(json['savedHistoryId']),
      dataSource: DataSourceInfo.fromJson(json['dataSource'] as Map<String, dynamic>?),
      warningGroups: WarningGroups.fromJson(json['warningGroups'] as Map<String, dynamic>?),
      ingredients: rawIngredients
          .map((e) => IngredientWarning.fromJson(e as Map<String, dynamic>))
          .toList(),
      interactions: rawInteractions
          .map((e) => InteractionWarningItem.fromJson(e as Map<String, dynamic>))
          .toList(),
      alternatives: rawAlts
          .map((e) => AlternativeProduct.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

int? _asInt(dynamic value) {
  if (value == null) return null;
  if (value is int) return value;
  return int.tryParse(value.toString());
}
