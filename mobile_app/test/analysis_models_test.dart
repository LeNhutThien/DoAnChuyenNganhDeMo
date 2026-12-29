import 'package:flutter_test/flutter_test.dart';
import 'package:mobile_app/models/analysis_models.dart';

void main() {
  group('AnalysisResult.fromJson', () {
    test('UNKNOWN + PARTIAL when no warnings but missing/unknown ingredient', () {
      final json = <String, dynamic>{
        'productTypeId': 1,
        'productTypeCode': 'THUC_PHAM',
        'warningLevel': 'UNKNOWN',
        'dataCompleteness': 'PARTIAL',
        'recommendation': 'Chưa đủ dữ liệu để đưa ra đánh giá đáng tin cậy.',
        'isPersonalized': false,
        'warningGroups': {'chung': <String>[], 'caNhan': <String>[], 'cheo': <String>[]},
        'ingredients': [
          {
            'input': 'Unknown Extract XYZ',
            'ingredientId': null,
            'canonicalName': null,
            'matchType': 'UNKNOWN',
            'warningLevel': 'UNKNOWN',
            'generalReasons': <String>[],
            'personalReasons': <String>[],
            'sources': <String>[],
          }
        ],
        'saferAlternatives': <dynamic>[],
      };

      final result = AnalysisResult.fromJson(json);
      expect(result.warningLevel, 'UNKNOWN');
      expect(result.warningLevel, isNot('GREEN'));
      expect(result.dataCompleteness, 'PARTIAL');
      expect(result.ingredients.single.matchType, 'UNKNOWN');
    });

    test('YELLOW + PARTIAL preserves both warningLevel and dataCompleteness', () {
      final json = <String, dynamic>{
        'productTypeId': 2,
        'productTypeCode': 'MY_PHAM',
        'warningLevel': 'YELLOW',
        'dataCompleteness': 'PARTIAL',
        'recommendation': 'Có thành phần cần thận trọng và một số thành phần chưa nhận diện được.',
        'isPersonalized': true,
        'warningGroups': {
          'chung': ['Salicylic Acid: Không dùng quá nồng độ cho phép'],
          'caNhan': <String>[],
          'cheo': ['May contain traces of soy'],
        },
        'ingredients': [
          {
            'input': 'BHA',
            'ingredientId': 10,
            'canonicalName': 'BHA',
            'matchType': 'EXACT',
            'warningLevel': 'YELLOW',
            'generalReasons': ['Không dùng quá nồng độ cho phép'],
            'personalReasons': <String>[],
            'sources': ['CIR'],
          },
          {
            'input': 'MSG',
            'ingredientId': null,
            'canonicalName': null,
            'matchType': 'UNKNOWN',
            'warningLevel': 'UNKNOWN',
            'generalReasons': <String>[],
            'personalReasons': <String>[],
            'sources': <String>[],
          },
        ],
      };

      final result = AnalysisResult.fromJson(json);
      expect(result.warningLevel, 'YELLOW');
      expect(result.dataCompleteness, 'PARTIAL');
      expect(result.warningGroups.cheo, ['May contain traces of soy']);
      expect(result.ingredients.length, 2);
      expect(result.ingredients[0].name, 'BHA');
      expect(result.ingredients[0].matchType, isNot('FUZZY'));
      expect(result.ingredients[1].matchType, isNot('FUZZY'));
    });
  });
}
