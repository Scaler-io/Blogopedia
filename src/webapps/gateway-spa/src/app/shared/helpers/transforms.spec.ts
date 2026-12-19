import { joinTransforms, splitTransforms } from './transforms';

describe('transforms', () => {
  it('splits header transforms from other YARP transforms', () => {
    const { headers, other } = splitTransforms([
      { PathPattern: '/api/v1/posts/{**catch-all}' },
      { RequestHeader: 'X-Team', Set: 'platform' },
      { ResponseHeaderRemove: 'Server' },
      { RequestHeader: 'X-Odd', Set: 'a', When: 'Always' },
    ]);

    expect(other).toEqual([{ PathPattern: '/api/v1/posts/{**catch-all}' }, { RequestHeader: 'X-Odd', Set: 'a', When: 'Always' }]);
    expect(headers).toEqual([
      { kind: 'request-set', name: 'X-Team', value: 'platform' },
      { kind: 'response-remove', name: 'Server', value: '' },
    ]);
  });

  it('joins rows back after the other transforms and drops blank rows', () => {
    const joined = joinTransforms(
      [
        { kind: 'request-append', name: 'X-Trace', value: '1' },
        { kind: 'request-set', name: ' ', value: 'ignored' },
      ],
      [{ PathRemovePrefix: '/svc' }],
    );

    expect(joined).toEqual([{ PathRemovePrefix: '/svc' }, { RequestHeader: 'X-Trace', Append: '1' }]);
    expect(joinTransforms([], null)).toBeNull();
  });
});
