import 'package:flutter_test/flutter_test.dart';
import 'package:mobile_app/models/analysis_models.dart';

void main() {
  test('Parses cross-contamination warnings separately from main ingredients', () {
    final result = AnalysisResult.fromJson({
      'warningLevel': 'GREEN',
      'dataCompleteness': 'FULL',
      'recommendation': 'Chưa phát hiện yếu tố cảnh báo.',
      'warningGroups': {
        'chung': <String>[],
        'caNhan': <String>[],
        'cheo': ['Có thể chứa đậu phộng'],
      },
      'ingredients': [
        {
          'input': 'Water',
          'canonicalName': 'Water',
          'matchType': 'EXACT',
          'warningLevel': 'GREEN',
          'generalReasons': <String>[],
          'personalReasons': <String>[],
        }
      ],
    });

    expect(result.ingredients.length, 1);
    expect(result.warningGroups.cheo, ['Có thể chứa đậu phộng']);
  });
}
