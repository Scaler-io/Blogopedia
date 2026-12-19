import { linesToMap, mapToLines, parseJsonArray, parseJsonObject, splitList } from './json';

describe('json helpers', () => {
  it('parses objects and rejects other JSON', () => {
    expect(parseJsonObject('', 'Metadata')).toEqual({ ok: true, value: null });
    expect(parseJsonObject('{"a":"b"}', 'Metadata')).toEqual({ ok: true, value: { a: 'b' } });
    expect(parseJsonObject('[1]', 'Metadata')).toEqual({ ok: false, error: 'Metadata must be a JSON object.' });
    expect(parseJsonObject('{', 'Metadata')).toEqual({ ok: false, error: 'Metadata is not valid JSON.' });
  });

  it('parses arrays', () => {
    expect(parseJsonArray('[{"PathPattern":"/x"}]', 'Transforms')).toEqual({ ok: true, value: [{ PathPattern: '/x' }] });
    expect(parseJsonArray('{}', 'Transforms').ok).toBe(false);
  });

  it('converts key=value lines both ways', () => {
    const map = linesToMap('team=platform\n\n owner = gateway ');
    expect(map).toEqual({ team: 'platform', owner: 'gateway' });
    expect(mapToLines(map)).toBe('team=platform\nowner=gateway');
    expect(linesToMap('  ')).toBeNull();
  });

  it('splits comma and newline lists', () => {
    expect(splitList('a, b\nc')).toEqual(['a', 'b', 'c']);
    expect(splitList(' ')).toBeNull();
  });
});
