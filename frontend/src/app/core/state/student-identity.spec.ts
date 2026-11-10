import { StudentIdentity } from './student-identity';

describe('StudentIdentity', () => {
  const key = 'campus-canteen.student-id';

  beforeEach(() => {
    localStorage.clear();
  });

  it('given a new browser, when asking for the student, then a GUID is created and kept', () => {
    const identity = new StudentIdentity();

    expect(identity.id).toMatch(/^[0-9a-f-]{36}$/);
    expect(localStorage.getItem(key)).toBe(identity.id);
  });

  it('given a stored student, when asking again, then the same id comes back', () => {
    localStorage.setItem(key, '0195c000-0000-7000-8000-000000000001');

    const identity = new StudentIdentity();

    expect(identity.id).toBe('0195c000-0000-7000-8000-000000000001');
  });
});
