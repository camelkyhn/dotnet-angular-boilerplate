namespace Boilerplate.Middleware.Base.Dto
{
    public class EntityDto<TKey> : IEntityDto<TKey>
    {
        public TKey Id { get; set; }
    }
}
